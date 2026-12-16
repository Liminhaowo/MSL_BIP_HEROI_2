using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AetherHud : MonoBehaviour
{
    private static AetherHud owner;
    public static bool IsActive => owner != null;
    private CampaignStatus status;
    private Health player;
    private PlayerMovement movement;
    private CharacterController playerController;
    private LightBeam beam;
    private SolarAwakening solar;
    private BipCamera cameraController;
    private CanvasGroup group;
    private RectTransform beamPanel;
    private RectTransform dashPanel;
    private RectTransform bossPanel;
    private AetherShape healthFill;
    private Image dashFill, bossFill;
    private RectTransform dashTrack;
    private Image[] energySegments;
    private Image[] trialSegments;
    private TMP_Text healthText, dashText, energyText, objectiveText, objectiveHeader, counterText, bossText, dialogueHint;
    private GameObject reticle, hitMarker;
    private float shownHealth = 1f;
    private float hitUntil;
    private float healthPulseUntil;
    private int lastHealth;
    private bool subscribed;

    public void Initialize(CampaignStatus source)
    {
        if (IsActive) { enabled = false; return; }
        owner = this;
        status = source;
        player = status.player;
        if (player != null)
        {
            movement = player.GetComponent<PlayerMovement>();
            playerController = player.GetComponent<CharacterController>();
            beam = player.GetComponentInChildren<LightBeam>(true);
            solar = player.GetComponent<SolarAwakening>();
        }
        if (Camera.main != null) cameraController = Camera.main.GetComponent<BipCamera>();
        Transform oldHealth = transform.Find("HealthBar");
        if (oldHealth != null) oldHealth.gameObject.SetActive(false);
        if (status.bossBar != null) status.bossBar.gameObject.SetActive(false);
        if (status.message != null) status.message.gameObject.SetActive(false);
        LightBeamEnergyBar oldBeam = GetComponentInChildren<LightBeamEnergyBar>(true);
        if (oldBeam != null)
        {
            oldBeam.enabled = false;
            if (oldBeam.visibility != null) oldBeam.visibility.alpha = 0f;
        }
        Build();
        Subscribe();
    }
    private void OnEnable() { Subscribe(); }
    private void Subscribe()
    {
        if (subscribed || player == null) return;
        player.OnChanged.AddListener(OnHealthChanged);
        Health.DamageApplied += OnDamageApplied;
        shownHealth = player.maxHealth > 0 ? (float)player.Current / player.maxHealth : 0f;
        lastHealth = player.Current;
        subscribed = true;
    }
    private void OnDisable()
    {
        if (subscribed)
        {
            if (player != null) player.OnChanged.RemoveListener(OnHealthChanged);
            Health.DamageApplied -= OnDamageApplied;
            subscribed = false;
        }
    }
    private void OnDestroy() { if (owner == this) owner = null; }
    private void OnHealthChanged(int current, int maximum)
    {
        if (current < lastHealth) healthPulseUntil = Time.unscaledTime + 0.22f;
        lastHealth = current;
        if (healthText != null) healthText.text = $"{current} / {maximum}";
    }
    private void OnDamageApplied(Health target, int amount, GameObject source)
    {
        if (amount <= 0 || target == null || target == player || player == null || source == null) return;
        if (source.transform.root == player.transform.root) hitUntil = Time.unscaledTime + 0.12f;
    }
    private void Build()
    {
        RectTransform root = Node(transform, "AetherHUD", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false; group.blocksRaycasts = false;
        RectTransform health = Node(root, "Vitalidade", new Vector2(0,1), new Vector2(0,1), new Vector2(145,-136), new Vector2(220,220));
        Shape(health, "Fundo", AetherShape.Geometry.Ring, new Vector2(216,216), AetherPalette.Alpha(AetherPalette.Void, 0.9f), 1f);
        Shape(health, "Base", AetherShape.Geometry.Ring, new Vector2(216,216), AetherPalette.Alpha(AetherPalette.Steel, 0.95f), 0.14f);
        Shape(health, "Orbita", AetherShape.Geometry.Ring, new Vector2(204,204), AetherPalette.Alpha(AetherPalette.Cyan, 0.65f), 0.018f);
        healthFill = Shape(health, "Vida", AetherShape.Geometry.Ring, new Vector2(180,180), AetherPalette.Green, 0.09f);
        Shape(health, "Visor", AetherShape.Geometry.Hexagon, new Vector2(68,52), AetherPalette.Alpha(AetherPalette.Cyan, 0.85f), 0.10f);
        ImageBar(health, new Vector2(-12, 0), new Vector2(7, 12), AetherPalette.Cyan);
        ImageBar(health, new Vector2(12, 0), new Vector2(7, 12), AetherPalette.Cyan);
        healthText = Label(health, "VidaAtual", new Vector2(0,-56), new Vector2(145,28), "", 22, TextAlignmentOptions.Center, AetherPalette.White);
        Label(health, "Titulo", new Vector2(0,-122), new Vector2(160,26), "VITALIDADE", 15, TextAlignmentOptions.Center, AetherPalette.White);

        RectTransform dash = Node(root, "Dash", Vector2.zero, Vector2.zero, new Vector2(35,161), new Vector2(285,64), new Vector2(0,0));
        dashPanel = dash;
        AddHudFrame(dash, AetherPalette.Mint);
        dashTrack = Node(dash, "Trilho", Vector2.zero, Vector2.one, new Vector2(42,8), new Vector2(-54,-35), new Vector2(0,0));
        Panel(dashTrack, AetherPalette.Alpha(AetherPalette.Steel, 0.95f));
        RectTransform dashFillRect = Node(dashTrack, "Preenchimento", Vector2.zero, new Vector2(0,1), Vector2.zero, Vector2.zero, new Vector2(0,0.5f));
        dashFill = Panel(dashFillRect, AetherPalette.Mint);
        Shape(Node(dash,"Icone",new Vector2(0,0.5f),new Vector2(0,0.5f),new Vector2(22,0),new Vector2(25,25)),"Losango",AetherShape.Geometry.Diamond,new Vector2(25,25),AetherPalette.Mint,0.18f);
        dashText = Label(dash, "Estado", new Vector2(20,14), new Vector2(225,23), "DASH  [C]", 17, TextAlignmentOptions.Left, AetherPalette.White);

        beamPanel = Node(root, "Energia", Vector2.zero, Vector2.zero, new Vector2(35,65), new Vector2(410,82), new Vector2(0,0));
        AddHudFrame(beamPanel, AetherPalette.Cyan);
        Shape(Node(beamPanel,"Icone",new Vector2(0,0.5f),new Vector2(0,0.5f),new Vector2(31,0),new Vector2(46,46)),"Nucleo",AetherShape.Geometry.Hexagon,new Vector2(46,46),AetherPalette.Cyan,0.10f);
        energyText = Label(beamPanel, "Estado", new Vector2(37,18), new Vector2(330,25), "LIGHTBEAM [Q]", 17, TextAlignmentOptions.Left, AetherPalette.White);
        energySegments = new Image[12];
        RectTransform track = Node(beamPanel,"Segmentos",new Vector2(0,0),new Vector2(1,0),new Vector2(67,12),new Vector2(-80,18),new Vector2(0,0));
        for (int i = 0; i < energySegments.Length; i++)
        {
            float left = (float)i / energySegments.Length, right = (float)(i + 1) / energySegments.Length;
            RectTransform segment = Node(track,"Segmento " + i,new Vector2(left,0),new Vector2(right,1),Vector2.zero,Vector2.zero);
            segment.offsetMin = new Vector2(1,0); segment.offsetMax = new Vector2(-1,0);
            Panel(segment,AetherPalette.Alpha(AetherPalette.Steel,1f));
            energySegments[i] = Fill(segment,AetherPalette.Cyan);
        }

        RectTransform objective = Node(root, "Objetivo", Vector2.one, Vector2.one, new Vector2(-34,-35), new Vector2(430,105), Vector2.one);
        AddHudFrame(objective, AetherPalette.Violet);
        counterText = Label(objective,"Contagem",new Vector2(-170,0),new Vector2(70,65),"",34,TextAlignmentOptions.Center,AetherPalette.Violet);
        objectiveHeader = Label(objective,"Cabecalho",new Vector2(35,36),new Vector2(330,18),"OBJETIVO",13,TextAlignmentOptions.MidlineLeft,AetherPalette.Violet);
        objectiveText = Label(objective,"Missao",new Vector2(35,2),new Vector2(330,56),"",20,TextAlignmentOptions.MidlineLeft,AetherPalette.White);
        int trialCount = ChapterProgression.Instance != null ? Mathf.Max(1, ChapterProgression.Instance.RequiredSentinels) : 6;
        trialSegments = new Image[trialCount];
        for (int i = 0; i < trialSegments.Length; i++)
        {
            float width = 138f / trialSegments.Length;
            RectTransform segment = Node(objective,"Progresso " + (i + 1),new Vector2(0.5f,0.5f),new Vector2(0.5f,0.5f),new Vector2(-128 + (i + 0.5f) * width,-38),new Vector2(Mathf.Max(1f, width - 2f),5));
            trialSegments[i] = Panel(segment,AetherPalette.Violet);
        }

        bossPanel = Node(root,"Imperador",new Vector2(0.5f,1),new Vector2(0.5f,1),new Vector2(0,-44),new Vector2(760,68),new Vector2(0.5f,1));
        Panel(bossPanel,AetherPalette.Alpha(AetherPalette.Void,0.88f));
        RectTransform bossTrack = Node(bossPanel,"Trilho",new Vector2(0,0),new Vector2(1,0),new Vector2(12,9),new Vector2(-24,15),new Vector2(0,0));
        Panel(bossTrack,AetherPalette.Alpha(AetherPalette.Steel,1f));
        bossFill = Fill(bossTrack,AetherPalette.Ruby);
        bossText = Label(bossPanel,"Nome",new Vector2(0,13),new Vector2(720,30),"IMPERADOR RUBRO",21,TextAlignmentOptions.Center,AetherPalette.White);

        RectTransform cross = Node(root,"Mira",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(34,34));
        reticle = cross.gameObject;
        ImageBar(cross,new Vector2(0,0),new Vector2(4,4),AetherPalette.Cyan);
        ImageBar(cross,new Vector2(-12,0),new Vector2(7,2),AetherPalette.White);
        ImageBar(cross,new Vector2(12,0),new Vector2(7,2),AetherPalette.White);
        ImageBar(cross,new Vector2(0,12),new Vector2(2,7),AetherPalette.White);
        ImageBar(cross,new Vector2(0,-12),new Vector2(2,7),AetherPalette.White);
        hitMarker = Shape(cross,"Acerto",AetherShape.Geometry.Diamond,new Vector2(32,32),AetherPalette.Gold,0.12f).gameObject;
        StyleDialogue();
    }
    private void LateUpdate()
    {
        if (group == null || player == null) return;
        bool menu = ChapterMenus.BlocksGameplay;
        ChapterProgression chapter = ChapterProgression.Instance;
        bool cinematic = chapter != null && chapter.GameplayLocked;
        group.alpha = Mathf.MoveTowards(group.alpha, menu || cinematic ? 0f : DialogueUI.Busy ? 0.35f : 1f, Time.unscaledDeltaTime * 5f);
        float currentHealth = player.maxHealth > 0 ? Mathf.Clamp01((float)player.Current / player.maxHealth) : 0f;
        shownHealth = Mathf.MoveTowards(shownHealth,currentHealth,Time.unscaledDeltaTime * 1.5f);
        healthFill.SetFill(shownHealth);
        healthFill.color = currentHealth <= 0.25f ? AetherPalette.Ruby : currentHealth <= 0.5f ? AetherPalette.Gold : AetherPalette.Green;
        if (Time.unscaledTime < healthPulseUntil)
            healthFill.color = Color.Lerp(healthFill.color, Color.white, Mathf.Clamp01((healthPulseUntil - Time.unscaledTime) / 0.22f));
        Set(healthText,$"{player.Current} / {player.maxHealth}");
        bool dialogue = DialogueUI.Busy;
        if (dashPanel.gameObject.activeSelf == dialogue) dashPanel.gameObject.SetActive(!dialogue);
        if (dialogueHint != null && DialogueUI.Instance != null)
            Set(dialogueHint, DialogueUI.Instance.IsRevealing ? "[E]  COMPLETAR" : "[E]  CONTINUAR");
        bool unavailable = DialogueUI.Busy || menu || cinematic || player.Current <= 0 || !Application.isFocused || Time.timeScale <= 0f;
        if (movement != null)
        {
            float cooldown = Mathf.Max(0.001f,movement.dashCooldown);
            float ready = 1f - Mathf.Clamp01(movement.DashRemaining / cooldown);
            // A extremidade esquerda permanece fixa durante a recarga.
            dashFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, dashTrack.rect.width * ready);
            dashFill.color = unavailable ? AetherPalette.Alpha(AetherPalette.Mint,0.35f) : AetherPalette.Mint;
            string dashState = movement.IsDashing ? "ATIVO" : unavailable || playerController == null || !playerController.enabled || !playerController.isGrounded ? "INDISPONÍVEL" : movement.DashRemaining > 0f ? "RECARREGANDO" : "DISPONÍVEL";
            Set(dashText,"DASH [C]  ·  " + dashState);
        }
        bool unlocked = QuestFlags.HasLightPulse && beam != null;
        bool showBeam = unlocked && !dialogue;
        if (beamPanel.gameObject.activeSelf != showBeam) beamPanel.gameObject.SetActive(showBeam);
        if (unlocked)
        {
            bool solarActive = solar != null && solar.Active;
            Color energyColor = solarActive ? AetherPalette.Gold : AetherPalette.Cyan;
            float total = beam.NormalizedEnergy * energySegments.Length;
            for (int i = 0; i < energySegments.Length; i++) { SetFill(energySegments[i],Mathf.Clamp01(total - i)); energySegments[i].color = energyColor; }
            string stateText = unavailable ? "INDISPONÍVEL" : beam.IsChanneling ? "CANALIZANDO" : beam.IsReady ? (beam.IsFull ? "PRONTO" : "RECARREGANDO · DISPONÍVEL") : beam.Energy <= 0f ? "ESGOTADO" : "RECARREGANDO";
            Set(energyText,(solarActive ? "SOLAR BEAM" : "LIGHTBEAM") + " [Q]  " + Mathf.RoundToInt(beam.NormalizedEnergy * 100f) + "%  ·  " + stateText);
        }
        if (chapter != null)
        {
            bool trial = chapter.Stage == ChapterStage.SentinelTrial || chapter.Stage == ChapterStage.ReturnToLumen;
            Set(objectiveHeader, chapter.Stage == ChapterStage.ReturnToLumen ? "PROVA CONCLUÍDA" : "OBJETIVO");
            Set(counterText,trial ? Mathf.Max(0,chapter.RequiredSentinels-chapter.DefeatedSentinels).ToString("00") : "");
            Set(objectiveText,chapter.Objective);
            for (int i = 0; i < trialSegments.Length; i++)
            {
                if (trialSegments[i].gameObject.activeSelf != trial) trialSegments[i].gameObject.SetActive(trial);
                trialSegments[i].color = i < chapter.DefeatedSentinels ? AetherPalette.Violet : AetherPalette.Alpha(AetherPalette.Steel, 0.9f);
            }
        }
        else
        {
            Set(counterText,""); Set(objectiveText,status.message != null ? status.message.text : "");
            foreach (Image segment in trialSegments) if (segment.gameObject.activeSelf) segment.gameObject.SetActive(false);
        }
        bool bossVisible = status.boss != null && status.boss.EncounterStarted && !QuestFlags.BossDefeated;
        if (bossPanel.gameObject.activeSelf != bossVisible) bossPanel.gameObject.SetActive(bossVisible);
        if (bossVisible && status.boss.health != null)
        {
            SetFill(bossFill,status.boss.health.maxHealth > 0 ? (float)status.boss.health.Current / status.boss.health.maxHealth : 0f);
            Set(bossText,"IMPERADOR RUBRO  ·  FASE " + status.boss.Phase);
        }
        bool hit = Time.unscaledTime < hitUntil;
        bool showCross = !menu && !cinematic && !DialogueUI.Busy && (hit || (cameraController != null && cameraController.IsAiming) || (beam != null && beam.IsChanneling));
        if (reticle.activeSelf != showCross) reticle.SetActive(showCross);
        if (hitMarker.activeSelf != hit) hitMarker.SetActive(hit);
    }
    private static void Set(TMP_Text text, string value) { if (text != null && text.text != value) text.text = value; }
    private static void SetFill(Image image, float value)
    {
        Vector2 max = image.rectTransform.anchorMax;
        float next = Mathf.Clamp01(value);
        if (Mathf.Abs(max.x - next) < 0.001f) return;
        max.x = next;
        image.rectTransform.anchorMax = max;
    }
    private void StyleDialogue()
    {
        DialogueUI ui = FindAnyObjectByType<DialogueUI>(FindObjectsInactive.Include);
        if (ui == null) return;
        if (ui.panel != null)
        {
            RectTransform panel = ui.panel.GetComponent<RectTransform>();
            Image image = ui.panel.GetComponent<Image>();
            if (image != null) { image.color = Color.clear; image.raycastTarget = false; }
            if (panel != null && panel.Find("AetherDialogueFrame") == null)
            {
                panel.anchorMin = new Vector2(0.16f, 0.035f);
                panel.anchorMax = new Vector2(0.84f, 0.27f);
                panel.offsetMin = panel.offsetMax = Vector2.zero;
                RectTransform frame = Node(panel, "AetherDialogueFrame", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                frame.SetAsFirstSibling();
                CutPanel(frame, "Contorno", Vector2.zero, Vector2.zero, AetherPalette.Alpha(AetherPalette.Cyan, 0.85f));
                CutPanel(frame, "Interior", Vector2.zero, new Vector2(-6, -6), AetherPalette.Alpha(AetherPalette.Void, 0.97f));
                RectTransform accent = Node(frame, "Faixa", new Vector2(0, 1), new Vector2(0.42f, 1), new Vector2(29, -15), new Vector2(-29, 4), new Vector2(0, 1));
                Panel(accent, AetherPalette.Cyan);
                RectTransform footer = Node(frame, "Rodape", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-31, 13), new Vector2(170, 23), new Vector2(1, 0));
                dialogueHint = footer.gameObject.AddComponent<TextMeshProUGUI>();
                dialogueHint.font = TMP_Settings.defaultFontAsset;
                dialogueHint.text = "[E]  CONTINUAR";
                dialogueHint.fontSize = 16;
                dialogueHint.color = AetherPalette.Cyan;
                dialogueHint.alignment = TextAlignmentOptions.Right;
                dialogueHint.raycastTarget = false;
            }
        }
        if (ui.nameText != null)
        {
            ui.nameText.color = AetherPalette.Cyan;
            SetDialogueTextRect(ui.nameText.rectTransform, new Vector2(.06f, .69f), new Vector2(.90f, .91f));
        }
        if (ui.lineText != null)
        {
            ui.lineText.color = AetherPalette.White;
            SetDialogueTextRect(ui.lineText.rectTransform, new Vector2(.06f, .19f), new Vector2(.94f, .66f));
        }
    }
    private static void CutPanel(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        RectTransform rect = Node(parent, name, Vector2.zero, Vector2.one, position, size);
        AetherShape shape = rect.gameObject.AddComponent<AetherShape>();
        shape.geometry = AetherShape.Geometry.CutPanel;
        shape.color = color;
        shape.raycastTarget = false;
    }
    private static void AddHudFrame(RectTransform parent, Color accent)
    {
        RectTransform frame = Node(parent, "Moldura", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        frame.SetAsFirstSibling();
        CutPanel(frame, "Borda", Vector2.zero, Vector2.zero, AetherPalette.Alpha(accent, 0.8f));
        CutPanel(frame, "Fundo", Vector2.zero, new Vector2(-4, -4), AetherPalette.Alpha(AetherPalette.Void, 0.94f));
    }
    private static void SetDialogueTextRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private static RectTransform Node(Transform parent,string name,Vector2 amin,Vector2 amax,Vector2 pos,Vector2 size,Vector2? pivot = null)
    {
        GameObject go = new GameObject(name,typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform; rect.SetParent(parent,false);
        rect.anchorMin=amin; rect.anchorMax=amax; rect.pivot=pivot ?? new Vector2(.5f,.5f);
        rect.anchoredPosition=pos; rect.sizeDelta=size; return rect;
    }
    private static Image Panel(RectTransform rect,Color color)
    {
        Image image=rect.gameObject.AddComponent<Image>(); image.color=color; image.raycastTarget=false; return image;
    }
    private static Image Fill(RectTransform parent,Color color)
    {
        RectTransform rect=Node(parent,"Preenchimento",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        return Panel(rect,color);
    }
    private static AetherShape Shape(RectTransform parent,string name,AetherShape.Geometry geometry,Vector2 size,Color color,float thickness)
    {
        RectTransform rect=Node(parent,name,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,size);
        AetherShape shape=rect.gameObject.AddComponent<AetherShape>(); shape.geometry=geometry; shape.color=color; shape.thickness=thickness; shape.raycastTarget=false; return shape;
    }
    private static TMP_Text Label(RectTransform parent,string name,Vector2 position,Vector2 size,string value,float font,TextAlignmentOptions align,Color color)
    {
        RectTransform rect=Node(parent,name,new Vector2(.5f,.5f),new Vector2(.5f,.5f),position,size);
        TextMeshProUGUI text=rect.gameObject.AddComponent<TextMeshProUGUI>(); text.font=TMP_Settings.defaultFontAsset; text.text=value; text.fontSize=font; text.alignment=align; text.color=color; text.raycastTarget=false; text.textWrappingMode=TextWrappingModes.Normal; return text;
    }
    private static void ImageBar(RectTransform parent,Vector2 position,Vector2 size,Color color)
    {
        RectTransform rect=Node(parent,"Traço",new Vector2(.5f,.5f),new Vector2(.5f,.5f),position,size); Panel(rect,color);
    }
}

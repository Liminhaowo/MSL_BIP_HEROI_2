using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-90)]
public sealed class ChapterMenus : MonoBehaviour
{
    private enum ScreenState { Main, Playing, Pause, Controls, Settings, Defeat, Victory }
    private ScreenState state = ScreenState.Main;
    private ScreenState returnTo;
    private static bool skipMain;
    private BipCamera cameraController;
    private Texture2D menuBackground;
    private Texture2D panelFill;
    private Texture2D panelOutline;
    private AetherMenuStage menuStage;
    private GUIStyle title, subtitle, body, small, button, rank;
    private int selected;
    private float enteredAt;
    private const float VictoryRevealSeconds = 1.6f;
    public static bool BlocksGameplay { get; private set; }
    public bool IsMainMenu => state == ScreenState.Main || ((state == ScreenState.Controls || state == ScreenState.Settings) && returnTo == ScreenState.Main);
    public static bool JustClosed => Time.frameCount <= closedFrame;
    private static int closedFrame = -1;

    private void Awake()
    {
        panelFill = CreatePanelTexture(false);
        panelOutline = CreatePanelTexture(true);
    }

    private void Start()
    {
        cameraController = Camera.main != null ? Camera.main.GetComponent<BipCamera>() : null;
        menuBackground = Resources.Load<Texture2D>("Aether/MenuBackground");
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            menuStage = gameObject.AddComponent<AetherMenuStage>();
            if (!menuStage.Initialize(player.transform)) { Destroy(menuStage); menuStage = null; }
        }
        if (skipMain) { skipMain = false; SetState(ScreenState.Playing); }
        else SetState(ScreenState.Main);
    }
    private void Update()
    {
        ChapterProgression chapter = ChapterProgression.Instance;
        if (state == ScreenState.Playing && chapter != null)
        {
            if (chapter.Stage == ChapterStage.PlayerDefeated)
            {
                if (chapter.Cinematics != null && chapter.Cinematics.IsBlockingSequence) return;
                SetState(ScreenState.Defeat);
                return;
            }
            if (chapter.Stage == ChapterStage.ChapterCompleted) { SetState(ScreenState.Victory); return; }
        }
        Keyboard keys = Keyboard.current;
        if (keys == null) return;
        if (keys.escapeKey.wasPressedThisFrame)
        {
            if ((state == ScreenState.Pause || state == ScreenState.Controls || state == ScreenState.Settings) && AetherSoundscape.Instance != null)
                AetherSoundscape.Instance.Back();
            if (state == ScreenState.Playing && (chapter == null || !chapter.GameplayLocked)) SetState(ScreenState.Pause);
            else if (state == ScreenState.Pause) SetState(ScreenState.Playing);
            else if (state == ScreenState.Controls || state == ScreenState.Settings) SetState(returnTo);
            return;
        }
        if (state == ScreenState.Playing) return;
        if (state == ScreenState.Victory && Time.unscaledTime - enteredAt < VictoryRevealSeconds &&
            (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame))
        {
            enteredAt = Time.unscaledTime - VictoryRevealSeconds;
            return;
        }
        int count = state == ScreenState.Main ? 4 : state == ScreenState.Pause ? 5 : state == ScreenState.Settings ? 7 : state == ScreenState.Controls ? 1 : 2;
        if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) { selected = (selected + 1) % count; if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Selection(); }
        if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) { selected = (selected + count - 1) % count; if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Selection(); }
        if (state == ScreenState.Settings)
        {
            float direction = keys.rightArrowKey.wasPressedThisFrame ? 1f : keys.leftArrowKey.wasPressedThisFrame ? -1f : 0f;
            if (direction != 0f && selected == 0 && cameraController != null) cameraController.SetSensitivity(cameraController.sensitivity + direction * 0.02f);
            if (direction != 0f && selected == 1) AetherSoundscape.SaveVolume(AudioListener.volume + direction * 0.05f);
            AetherSoundscape sound = AetherSoundscape.Instance;
            if (direction != 0f && sound != null && selected == 2) sound.SetMusicLevel(sound.MusicLevel + direction * 0.05f);
            if (direction != 0f && sound != null && selected == 3) sound.SetEffectsLevel(sound.EffectsLevel + direction * 0.05f);
            if (direction != 0f && sound != null && selected == 4) sound.SetAmbienceLevel(sound.AmbienceLevel + direction * 0.05f);
        }
        if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Activate(selected);
    }
    private void Activate(int index)
    {
        if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Confirm();
        if (state == ScreenState.Main)
        {
            if (index == 0)
            {
                ChapterStatistics.NewCampaign();
                SetState(ScreenState.Playing);
                if (ChapterProgression.Instance != null && ChapterProgression.Instance.Cinematics != null)
                    ChapterProgression.Instance.Cinematics.PlayOpeningSequence();
            }
            else if (index == 1) { returnTo = state; SetState(ScreenState.Controls); }
            else if (index == 2) { returnTo = state; SetState(ScreenState.Settings); }
            else Quit();
        }
        else if (state == ScreenState.Pause)
        {
            if (index == 0) SetState(ScreenState.Playing);
            else if (index == 1) { returnTo = state; SetState(ScreenState.Controls); }
            else if (index == 2) { returnTo = state; SetState(ScreenState.Settings); }
            else if (index == 3) Restart(false);
            else MainMenu();
        }
        else if (state == ScreenState.Controls) SetState(returnTo);
        else if (state == ScreenState.Settings)
        {
            if (index == 5) Screen.fullScreen = !Screen.fullScreen;
            else if (index == 6) SetState(returnTo);
        }
        else if (state == ScreenState.Defeat || state == ScreenState.Victory)
        {
            if (index == 0) Restart(false); else MainMenu();
        }
    }
    private void SetState(ScreenState next)
    {
        state = next;
        if (menuStage != null) menuStage.SetVisible(next == ScreenState.Main);
        selected = 0;
        enteredAt = Time.unscaledTime;
        BlocksGameplay = state != ScreenState.Playing;
        Time.timeScale = BlocksGameplay ? 0f : 1f;
        if (!BlocksGameplay) closedFrame = Time.frameCount + 1;
        if (cameraController != null) cameraController.SetMenuCursor(BlocksGameplay);
        else { Cursor.lockState = BlocksGameplay ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = BlocksGameplay; }
    }
    private void Restart(bool fresh)
    {
        if (fresh) ChapterStatistics.NewCampaign(); else ChapterStatistics.Restarted();
        Time.timeScale = 1f; skipMain = true; BlocksGameplay = false;
        SceneManager.LoadScene("Main");
    }
    private void MainMenu()
    {
        Time.timeScale = 1f; skipMain = false; BlocksGameplay = false;
        SceneManager.LoadScene("Main");
    }
    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private void Styles()
    {
        if (title != null) return;
        title = Style(78, FontStyle.Bold, TextAnchor.MiddleLeft, AetherPalette.White);
        subtitle = Style(22, FontStyle.Normal, TextAnchor.MiddleLeft, AetherPalette.Cyan);
        body = Style(25, FontStyle.Normal, TextAnchor.MiddleLeft, AetherPalette.White);
        body.wordWrap = true;
        small = Style(18, FontStyle.Normal, TextAnchor.MiddleLeft, AetherPalette.Alpha(AetherPalette.White, 0.7f));
        button = Style(25, FontStyle.Normal, TextAnchor.MiddleLeft, AetherPalette.White);
        button.hover.textColor = AetherPalette.Cyan;
        button.active.textColor = AetherPalette.Gold;
        button.focused.textColor = AetherPalette.Cyan;
        rank = Style(210, FontStyle.Bold, TextAnchor.MiddleCenter, AetherPalette.Gold);
    }
    private static GUIStyle Style(int size, FontStyle weight, TextAnchor anchor, Color color)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, alignment = anchor, richText = false };
        style.normal.textColor = color;
        return style;
    }
    private static void Block(Rect r, Color color)
    {
        Color before = GUI.color; GUI.color = color; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = before;
    }
    private void AngularPanel(Rect rect, Color fill, Color outline)
    {
        Color before = GUI.color;
        if (panelFill != null) { GUI.color = fill; GUI.DrawTexture(rect, panelFill, ScaleMode.StretchToFill, true); }
        else Block(rect, fill);
        if (panelOutline != null) { GUI.color = outline; GUI.DrawTexture(rect, panelOutline, ScaleMode.StretchToFill, true); }
        GUI.color = before;
    }
    private static Texture2D CreatePanelTexture(bool outlineOnly)
    {
        const int width = 128, height = 64, cut = 12, edge = 2;
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int bottomLeft = x + y, topLeft = x + height - 1 - y;
            int bottomRight = width - 1 - x + y, topRight = width - 1 - x + height - 1 - y;
            bool inside = (x >= cut || y >= cut || bottomLeft >= cut) &&
                          (x >= cut || y < height - cut || topLeft >= cut) &&
                          (x < width - cut || y >= cut || bottomRight >= cut) &&
                          (x < width - cut || y < height - cut || topRight >= cut);
            bool border = x < edge || x >= width - edge || y < edge || y >= height - edge ||
                          Mathf.Abs(bottomLeft - cut) < edge || Mathf.Abs(topLeft - cut) < edge ||
                          Mathf.Abs(bottomRight - cut) < edge || Mathf.Abs(topRight - cut) < edge;
            bool visible = inside && (!outlineOnly || border);
            pixels[y * width + x] = visible ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        }
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = outlineOnly ? "Moldura angular da interface" : "Painel angular da interface",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        texture.SetPixels32(pixels); texture.Apply(false, true);
        return texture;
    }
    private void Option(int index, string text, float x, float y, float width = 420f)
    {
        Rect rect = new Rect(x, y, width, 62f);
        if (Event.current.type == EventType.MouseMove && rect.Contains(Event.current.mousePosition) && selected != index)
        {
            selected = index;
            if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Selection();
        }
        bool active = selected == index;
        AngularPanel(rect, AetherPalette.Alpha(AetherPalette.Steel, active ? 0.94f : 0.48f),
            AetherPalette.Alpha(AetherPalette.Cyan, active ? 0.85f : 0.24f));
        Block(new Rect(x, y, active ? 4f : 2f, 62f), AetherPalette.Alpha(AetherPalette.Cyan, active ? 1f : 0.35f));
        Block(new Rect(x + 18f, y + 30f, 8f, 2f), active ? AetherPalette.Cyan : AetherPalette.Alpha(AetherPalette.White, 0.35f));
        if (GUI.Button(new Rect(x + 45f, y, width - 45f, 62f), text, button)) Activate(index);
    }
    private void OnGUI()
    {
        if (state == ScreenState.Playing) return;
        Styles();
        if (state == ScreenState.Main && menuBackground != null)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), menuBackground, ScaleMode.ScaleAndCrop);
        else Block(new Rect(0, 0, Screen.width, Screen.height), new Color(0.015f, 0.035f, 0.06f, 0.91f));
        Matrix4x4 old = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        Vector3 offset = new Vector3((Screen.width - 1920f * scale) * 0.5f, (Screen.height - 1080f * scale) * 0.5f, 0f);
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
        if (state == ScreenState.Main) DrawMain();
        else if (state == ScreenState.Victory) DrawVictory();
        else DrawPanel();
        GUI.matrix = old;
    }
    private void Brand(float x, float y)
    {
        float reveal = Mathf.Clamp01((Time.unscaledTime - enteredAt) / 0.35f);
        Block(new Rect(x, y + 14f, 8f, 70f), AetherPalette.Cyan);
        Block(new Rect(x + 18f, y + 15f, 58f, 4f), AetherPalette.Cyan);
        GUI.Label(new Rect(x + 24f, y, 480f, 100f), "BipRPG", title);
        Block(new Rect(x + 26f, y + 91f, 310f * reveal, 2f), AetherPalette.Cyan);
        GUI.Label(new Rect(x + 26f, y + 103f, 470f, 40f), "A ASCENSÃO DA LUZ", subtitle);
    }
    private void DrawMain()
    {
        if (menuStage != null && menuStage.Texture != null)
            GUI.DrawTexture(new Rect(995f, 70f, 800f, 940f), menuStage.Texture, ScaleMode.ScaleToFit);
        Brand(132f, 120f);
        GUI.Label(new Rect(158f, 300f, 450f, 38f), "CAPÍTULO I  /  A JORNADA COMEÇA", small);
        Option(0, "JOGAR", 154f, 365f); Option(1, "CONTROLES", 154f, 443f);
        Option(2, "CONFIGURAÇÕES", 154f, 521f); Option(3, "SAIR", 154f, 599f);
        GUI.Label(new Rect(158f, 955f, 550f, 42f), "LUZ  •  TECNOLOGIA  •  AVENTURA", small);
    }
    private void DrawPanel()
    {
        AngularPanel(new Rect(145f, 105f, 760f, 850f), AetherPalette.Alpha(AetherPalette.Void, 0.92f), AetherPalette.Alpha(AetherPalette.Cyan, 0.72f));
        Block(new Rect(145f, 105f, 4f, 850f), state == ScreenState.Defeat ? AetherPalette.Ruby : AetherPalette.Cyan);
        Brand(188f, 125f);
        float x = 214f, y = 340f;
        if (state == ScreenState.Pause)
        {
            GUI.Label(new Rect(x, y-55f, 540f, 50f), "PAUSA", subtitle);
            Option(0,"CONTINUAR",x,y); Option(1,"CONTROLES",x,y+75); Option(2,"CONFIGURAÇÕES",x,y+150); Option(3,"REINICIAR CAPÍTULO",x,y+225); Option(4,"MENU PRINCIPAL",x,y+300);
        }
        else if (state == ScreenState.Controls)
        {
            GUI.Label(new Rect(x,y-45f,540f,50f),"CONTROLES",subtitle);
            ControlGroup(x, y + 20f, "MOVIMENTAÇÃO", "WASD", "Andar", "SHIFT", "Correr", "ESPAÇO", "Pular");
            ControlGroup(x + 305f, y + 20f, "CÂMERA", "MOUSE", "Olhar", "RMB", "Mirar", "", "");
            ControlGroup(x, y + 180f, "COMBATE", "LMB", "LightPulse", "F", "Corpo a corpo", "", "");
            ControlGroup(x + 305f, y + 180f, "HABILIDADES", "Q", "LightBeam", "C", "Dash", "", "");
            ControlGroup(x, y + 320f, "INTERAÇÃO", "E", "Conversar", "", "", "", "");
            ControlGroup(x + 305f, y + 320f, "SISTEMA", "ESC", "Pausar / voltar", "ENTER", "Pular cena", "", "");
            Option(0,"VOLTAR",x,y+465f);
        }
        else if (state == ScreenState.Settings)
        {
            GUI.Label(new Rect(x,y-45f,540f,50f),"CONFIGURAÇÕES",subtitle);
            if (selected == 0) Block(new Rect(x - 12f, y, 3f, 58f), AetherPalette.Cyan);
            GUI.Label(new Rect(x,y,550f,32f),$"SENSIBILIDADE DA CÂMERA   {(cameraController != null ? cameraController.sensitivity : 0f):F2}",small);
            if (cameraController != null)
            {
                float sensitivity = GUI.HorizontalSlider(new Rect(x,y+35f,460f,24f),cameraController.sensitivity,0.02f,0.4f);
                if (!Mathf.Approximately(sensitivity, cameraController.sensitivity)) cameraController.SetSensitivity(sensitivity);
            }
            if (selected == 1) Block(new Rect(x - 12f, y + 70f, 3f, 58f), AetherPalette.Cyan);
            GUI.Label(new Rect(x,y+70f,550f,32f),$"VOLUME GERAL   {AudioListener.volume:P0}",small);
            float volume = GUI.HorizontalSlider(new Rect(x,y+105f,460f,24f),AudioListener.volume,0f,1f);
            if (!Mathf.Approximately(volume, AudioListener.volume)) AetherSoundscape.SaveVolume(volume);
            AetherSoundscape sound = AetherSoundscape.Instance;
            if (sound != null)
            {
                float music = VolumeRow(x, y + 140f, 2, "MÚSICA", sound.MusicLevel);
                float effects = VolumeRow(x, y + 210f, 3, "EFEITOS", sound.EffectsLevel);
                float ambience = VolumeRow(x, y + 280f, 4, "AMBIÊNCIA", sound.AmbienceLevel);
                if (!Mathf.Approximately(music, sound.MusicLevel)) sound.SetMusicLevel(music);
                if (!Mathf.Approximately(effects, sound.EffectsLevel)) sound.SetEffectsLevel(effects);
                if (!Mathf.Approximately(ambience, sound.AmbienceLevel)) sound.SetAmbienceLevel(ambience);
            }
            Option(5,Screen.fullScreen ? "TELA CHEIA  •  ATIVA" : "TELA CHEIA  •  DESATIVADA",x,y+355f);
            Option(6,"VOLTAR",x,y+425f);
        }
        else if (state == ScreenState.Defeat)
        {
            GUI.Label(new Rect(x,y-30f,620f,60f),"BIP FICOU SEM ENERGIA",body);
            Option(0,"TENTAR NOVAMENTE",x,y+65f); Option(1,"MENU PRINCIPAL",x,y+145f);
        }
    }
    private float VolumeRow(float x, float y, int index, string label, float value)
    {
        if (selected == index) Block(new Rect(x - 12f, y, 3f, 58f), AetherPalette.Cyan);
        GUI.Label(new Rect(x, y, 550f, 32f), $"{label}   {value:P0}", small);
        return GUI.HorizontalSlider(new Rect(x, y + 35f, 460f, 24f), value, 0f, 1f);
    }
    private void ControlGroup(float x, float y, string heading, string k1, string v1, string k2, string v2, string k3, string v3)
    {
        GUI.Label(new Rect(x, y, 285f, 25f), heading, small);
        Block(new Rect(x, y + 27f, 260f, 1f), AetherPalette.Alpha(AetherPalette.Cyan, 0.5f));
        ControlRow(x, y + 34f, k1, v1);
        ControlRow(x, y + 70f, k2, v2);
        ControlRow(x, y + 106f, k3, v3);
    }
    private void ControlRow(float x, float y, string key, string description)
    {
        if (string.IsNullOrEmpty(key)) return;
        AngularPanel(new Rect(x, y, 100f, 28f), AetherPalette.Alpha(AetherPalette.Steel, 0.95f), AetherPalette.Alpha(AetherPalette.Cyan, 0.55f));
        Block(new Rect(x, y, 3f, 28f), AetherPalette.Cyan);
        GUI.Label(new Rect(x + 9f, y, 88f, 28f), key, small);
        GUI.Label(new Rect(x + 110f, y, 170f, 28f), description, small);
    }
    private void DrawVictory()
    {
        ChapterStatistics stats = ChapterStatistics.Instance;
        float elapsed = Time.unscaledTime - enteredAt;
        AngularPanel(new Rect(110f,115f,1700f,850f),AetherPalette.Alpha(AetherPalette.Steel,0.8f),AetherPalette.Alpha(AetherPalette.Gold,0.82f));
        Block(new Rect(110f,115f,1700f,4f),AetherPalette.Gold);
        GUI.Label(new Rect(160f,145f,1000f,100f),"CAPÍTULO CONCLUÍDO",title);
        GUI.Label(new Rect(165f,250f,900f,40f),"BIPRPG   /   A ASCENSÃO DA LUZ",subtitle);
        if (stats != null && stats.Finished)
        {
            string value = stats.Rank;
            rank.normal.textColor = value.StartsWith("S") ? AetherPalette.Gold : value.StartsWith("A") ? AetherPalette.Cyan : value.StartsWith("B") ? new Color(0.75f, 0.82f, 0.87f) : value.StartsWith("C") ? new Color(0.75f, 0.46f, 0.25f) : new Color(0.55f, 0.59f, 0.62f);
            if (elapsed >= 1.2f)
            {
                RankEmblem(new Vector2(1390f,425f),rank.normal.textColor);
                GUI.Label(new Rect(1210f,290f,360f,270f),value.Substring(0,1),rank);
                GUI.Label(new Rect(1190f,580f,460f,55f),value,body);
            }
            if (elapsed >= 0.3f) GUI.Label(new Rect(170f,350f,900f,130f),
                $"SENTINELAS DA PROVAÇÃO     {stats.RequiredDefeated}/{stats.RequiredTotal}\nSENTINELAS INVOCADAS          {stats.SummonedDefeated}\nIMPERADOR RUBRO                 {(QuestFlags.BossDefeated ? "DERROTADO" : "—")}",body);
            if (elapsed >= 0.65f) GUI.Label(new Rect(170f,480f,900f,90f),
                $"TEMPO                                          {Mathf.FloorToInt(stats.TimeElapsed / 60f):00}:{Mathf.FloorToInt(stats.TimeElapsed % 60f):00}\nDANO RECEBIDO                          {stats.DamageReceived}",body);
            if (elapsed >= 0.9f) GUI.Label(new Rect(170f,570f,900f,45f),$"PONTUAÇÃO                                  {stats.Score:N0}",body);
            string precision = "PULSE  " + (stats.PulsesFired > 0 ? stats.PulseAccuracy.ToString("P0") : "—") + "     BEAM  " + (stats.BeamDuration > 0 ? stats.BeamAccuracy.ToString("P0") : "—");
            if (elapsed >= 0.65f) GUI.Label(new Rect(170f,635f,900f,50f),precision,small);
            if (elapsed >= 0.65f) GUI.Label(new Rect(170f,685f,900f,45f),$"MORTES  {ChapterStatistics.SessionDeaths}    REINÍCIOS  {ChapterStatistics.SessionRestarts}",small);
        }
        else GUI.Label(new Rect(170f,370f,900f,70f),"Estatísticas indisponíveis.",body);
        if (elapsed >= VictoryRevealSeconds)
        {
            Option(0,"JOGAR NOVAMENTE",170f,790f); Option(1,"MENU PRINCIPAL",620f,790f);
        }
        else GUI.Label(new Rect(170f,790f,900f,45f),"ENTER PARA MOSTRAR RESULTADOS",small);
    }
    private static void RankEmblem(Vector2 center, Color color)
    {
        Matrix4x4 previous = GUI.matrix;
        GUIUtility.RotateAroundPivot(45f, center);
        float half = 153f;
        Block(new Rect(center.x-half+10f,center.y-half+10f,half*2f-20f,half*2f-20f),AetherPalette.Alpha(AetherPalette.Void,0.65f));
        Block(new Rect(center.x-half,center.y-half,half*2f,4f),color);
        Block(new Rect(center.x-half,center.y+half-4f,half*2f,4f),color);
        Block(new Rect(center.x-half,center.y-half,4f,half*2f),color);
        Block(new Rect(center.x+half-4f,center.y-half,4f,half*2f),color);
        float inner = half - 18f;
        Block(new Rect(center.x-inner,center.y-inner,inner*2f,2f),AetherPalette.Alpha(color,0.45f));
        Block(new Rect(center.x-inner,center.y+inner-2f,inner*2f,2f),AetherPalette.Alpha(color,0.45f));
        Block(new Rect(center.x-inner,center.y-inner,2f,inner*2f),AetherPalette.Alpha(color,0.45f));
        Block(new Rect(center.x+inner-2f,center.y-inner,2f,inner*2f),AetherPalette.Alpha(color,0.45f));
        GUI.matrix = previous;
    }
    private void OnDestroy()
    {
        BlocksGameplay = false; Time.timeScale = 1f;
        if (panelFill != null) Destroy(panelFill);
        if (panelOutline != null) Destroy(panelOutline);
    }
}

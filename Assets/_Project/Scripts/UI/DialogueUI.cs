using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }
    public static bool Busy => (Instance != null && Instance.panel != null && Instance.panel.activeSelf) ||
                              (Instance != null && Time.frameCount <= Instance.busyThroughFrame);

    [Header("Interface")]
    public GameObject panel;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI lineText;
    public PlayerMovement playerMovement;

    [Header("Revelação do texto")]
    [Min(0f)] public float charactersPerSecond = 40f;

    private InputAction interactAction;
    private DialogueData activeDialogue;
    private List<string> activeLines;
    private bool chapterConversation;
    private int lineIndex;
    private int busyThroughFrame = -1;
    private int openedFrame = -1;
    private Transform activeSpeaker;
    public Transform ActiveSpeaker => activeSpeaker;
    private float visibleCharacters;
    private int totalCharacters;
    public bool IsRevealing => panel != null && panel.activeInHierarchy && lineText != null && lineText.maxVisibleCharacters < totalCharacters;

    public bool IsConversationWith(Transform speaker)
    {
        return speaker != null && activeSpeaker == speaker && panel != null && panel.activeInHierarchy;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Há mais de um DialogueUI ativo na cena.", this);
            enabled = false;
            return;
        }

        Instance = this;
        interactAction = InputSystem.actions.FindAction("Interact");

        if (panel != null)
            panel.SetActive(false);
    }

    private void Update()
    {
        if (ChapterMenus.BlocksGameplay || ChapterMenus.JustClosed || panel == null || !panel.activeSelf || Time.frameCount <= openedFrame)
            return;

        if (interactAction != null && interactAction.WasPressedThisFrame())
        {
            if (lineText != null && lineText.maxVisibleCharacters < totalCharacters)
            {
                visibleCharacters = totalCharacters;
                lineText.maxVisibleCharacters = totalCharacters;
            }
            else Advance();
            return;
        }
        if (lineText != null && lineText.maxVisibleCharacters < totalCharacters)
        {
            visibleCharacters = Mathf.Min(totalCharacters, visibleCharacters + Mathf.Max(0f, charactersPerSecond) * Time.deltaTime);
            lineText.maxVisibleCharacters = Mathf.FloorToInt(visibleCharacters);
        }
    }

    public void Open(DialogueData dialogue, Transform speaker = null)
    {
        if (dialogue == null || dialogue.lines == null || dialogue.lines.Count == 0)
        {
            Debug.LogError("O diálogo não tem falas configuradas.", this);
            return;
        }

        if (panel == null || nameText == null || lineText == null)
        {
            Debug.LogError("DialogueUI precisa de painel e textos atribuídos.", this);
            return;
        }

        activeDialogue = dialogue;
        chapterConversation = ChapterProgression.Instance != null && dialogue.unlocksLightPulse;
        activeLines = chapterConversation ? ChapterProgression.Instance.LinesFor(dialogue) : dialogue.lines;
        activeSpeaker = speaker;
        if (ChapterCinematics.Instance != null)
            ChapterCinematics.Instance.BeginDialogueShot(speaker);
        lineIndex = 0;
        openedFrame = Time.frameCount;
        busyThroughFrame = Time.frameCount;
        panel.SetActive(true);
        if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Dialogue();

        ShowCurrentLine();
    }

    private void Advance()
    {
        lineIndex++;
        if (lineIndex < activeLines.Count)
        {
            if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Dialogue();
            ShowCurrentLine();
            return;
        }

        if (chapterConversation && ChapterProgression.Instance != null)
            ChapterProgression.Instance.DialogueFinished();
        else if (activeDialogue.unlocksLightPulse)
            QuestFlags.HasLightPulse = true;

        if (ChapterCinematics.Instance != null)
            ChapterCinematics.Instance.EndDialogueShot();

        activeDialogue = null;
        activeLines = null;
        chapterConversation = false;
        activeSpeaker = null;
        panel.SetActive(false);
        if (AetherSoundscape.Instance != null) AetherSoundscape.Instance.Back();
        busyThroughFrame = Time.frameCount;
    }

    private void ShowCurrentLine()
    {
        if (ChapterCinematics.Instance != null)
            ChapterCinematics.Instance.SetDialogueLineShot(activeSpeaker, lineIndex);
        nameText.text = activeDialogue.speakerName;
        lineText.text = activeLines[lineIndex];
        lineText.ForceMeshUpdate();
        totalCharacters = lineText.textInfo.characterCount;
        visibleCharacters = charactersPerSecond > 0f ? 0f : totalCharacters;
        lineText.maxVisibleCharacters = (int)visibleCharacters;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        if (ChapterCinematics.Instance != null)
            ChapterCinematics.Instance.EndDialogueShot();
        Instance = null;
    }
}

using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Aula2Setup
{
    private const string DataFolder = "Assets/_Project/Data";
    private const string PrefabsFolder = "Assets/_Project/Prefabs";
    private const string MaterialsFolder = "Assets/_Project/Materials";
    private const string DialogueAssetPath = DataFolder + "/Lumen_Intro.asset";
    private const string PulsePrefabPath = PrefabsFolder + "/LightPulse.prefab";

    [MenuItem("BipRPG/Aula 2/Criar Barra de Vida")]
    public static void CriarBarraDeVida()
    {
        GameObject player = FindPlayer();
        if (player == null)
            return;

        Health health = player.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(player);

        CriarBarra(health, "HealthBar", new Color(0.1f, 0.85f, 1f, 1f), false);
    }

    internal static HealthBar CriarBarra(Health health, string objectName, Color color, bool right)
    {
        Canvas canvas = GetOrCreateCanvas("HUD");
        Transform existing = canvas.transform.Find(objectName);
        GameObject barObject = existing != null ? existing.gameObject : new GameObject(objectName, typeof(RectTransform), typeof(Slider));
        if (existing == null)
            Undo.RegisterCreatedObjectUndo(barObject, "Criar barra de vida");
        if (barObject.GetComponent<Slider>() == null)
            Undo.AddComponent<Slider>(barObject);

        barObject.transform.SetParent(canvas.transform, false);
        RectTransform barRect = (RectTransform)barObject.transform;
        barRect.anchorMin = new Vector2(right ? 1f : 0f, 1f);
        barRect.anchorMax = barRect.anchorMin;
        barRect.pivot = barRect.anchorMin;
        barRect.anchoredPosition = new Vector2(right ? -32f : 32f, -32f);
        barRect.sizeDelta = new Vector2(320f, 28f);

        Slider slider = barObject.GetComponent<Slider>();
        Image background = GetOrAddImage(barObject);
        background.color = new Color(0.08f, 0.12f, 0.16f, 0.9f);

        Transform fillArea = barObject.transform.Find("Fill Area");
        GameObject fillAreaObject = fillArea != null ? fillArea.gameObject : new GameObject("Fill Area", typeof(RectTransform));
        fillAreaObject.transform.SetParent(barObject.transform, false);
        RectTransform fillAreaRect = (RectTransform)fillAreaObject.transform;
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(4f, 4f);
        fillAreaRect.offsetMax = new Vector2(-4f, -4f);

        Transform fill = fillAreaObject.transform.Find("Fill");
        GameObject fillObject = fill != null ? fill.gameObject : new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillAreaObject.transform, false);
        RectTransform fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        GetOrAddImage(fillObject).color = color;

        slider.fillRect = fillRect;
        slider.handleRect = null;
        slider.targetGraphic = background;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.direction = Slider.Direction.LeftToRight;
        slider.transition = Selectable.Transition.None;
        slider.interactable = false;

        HealthBar healthBar = barObject.GetComponent<HealthBar>();
        if (healthBar == null)
            healthBar = Undo.AddComponent<HealthBar>(barObject);
        healthBar.health = health;
        healthBar.slider = slider;

        EditorSceneManager.MarkSceneDirty(health.gameObject.scene);
        return healthBar;
    }

    [MenuItem("BipRPG/Aula 2/Criar Falas do Lumen")]
    public static void CriarFalasDoLumen()
    {
        EnsureFolder(DataFolder);
        DialogueData dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(DialogueAssetPath);
        if (dialogue != null)
            return;
        dialogue = ScriptableObject.CreateInstance<DialogueData>();
        AssetDatabase.CreateAsset(dialogue, DialogueAssetPath);

        dialogue.speakerName = "Arcano Lumen";
        dialogue.unlocksLightPulse = true;
        dialogue.lines = new System.Collections.Generic.List<string>
        {
            "Bip! Você ainda brilha azul.",
            "O Imperador Rubro roubou o Núcleo Aurora.",
            "Leve o Pulso de Luz. Use quando ele baixar a guarda."
        };
        EditorUtility.SetDirty(dialogue);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Asset de diálogo Lumen_Intro criado em " + DialogueAssetPath);
    }

    [MenuItem("BipRPG/Aula 2/Criar Caixa de Diálogo")]
    public static void CriarCaixaDeDialogo()
    {
        Canvas canvas = GetOrCreateCanvas("HUD");
        GameObject panel = FindOrCreateChild(canvas.transform, "DialoguePanel", typeof(RectTransform), typeof(Image));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = new Vector2(0.08f, 0.04f);
        panelRect.anchorMax = new Vector2(0.92f, 0.28f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        GetOrAddImage(panel).color = new Color(0.025f, 0.055f, 0.09f, 0.94f);

        TextMeshProUGUI nameText = CreateText(panel.transform, "NameText", new Vector2(0.04f, 0.66f), new Vector2(0.96f, 0.92f), 30f);
        nameText.color = new Color(0.25f, 0.88f, 1f);
        TextMeshProUGUI lineText = CreateText(panel.transform, "LineText", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.64f), 24f);
        lineText.color = Color.white;

        GameObject dialogueObject = FindOrCreateChild(canvas.transform, "DialogueUI", typeof(RectTransform));
        DialogueUI dialogueUI = dialogueObject.GetComponent<DialogueUI>();
        if (dialogueUI == null)
            dialogueUI = Undo.AddComponent<DialogueUI>(dialogueObject);

        dialogueUI.panel = panel;
        dialogueUI.nameText = nameText;
        dialogueUI.lineText = lineText;
        GameObject player = FindPlayer();
        dialogueUI.playerMovement = player != null ? player.GetComponent<PlayerMovement>() : null;
        panel.SetActive(false);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        WarnIfTmpFontMissing();
        Debug.Log("Caixa de diálogo da Aula 2 criada.");
    }

    [MenuItem("BipRPG/Aula 2/Configurar Lumen")]
    public static void ConfigurarLumen()
    {
        GameObject lumen = Selection.activeGameObject;
        if (lumen == null)
        {
            Debug.LogWarning("Selecione o objeto do Arcano Lumen antes de configurar.");
            return;
        }

        SphereCollider trigger = lumen.GetComponent<SphereCollider>();
        if (trigger == null)
            trigger = Undo.AddComponent<SphereCollider>(lumen);
        Undo.RecordObject(trigger, "Configurar trigger do Lumen");
        trigger.isTrigger = true;
        trigger.radius = 2.5f;

        Canvas canvas = GetOrCreateCanvas("HUD");
        GameObject promptObject = FindOrCreateChild(canvas.transform, "InteractPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
        TextMeshProUGUI prompt = promptObject.GetComponent<TextMeshProUGUI>();
        if (prompt == null)
            prompt = Undo.AddComponent<TextMeshProUGUI>(promptObject);
        prompt.text = "Pressione E para conversar";
        prompt.fontSize = 26f;
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.color = Color.white;
        RectTransform rect = (RectTransform)promptObject.transform;
        rect.anchorMin = new Vector2(0.25f, 0.3f);
        rect.anchorMax = new Vector2(0.75f, 0.38f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        promptObject.SetActive(false);

        Interactable interactable = lumen.GetComponent<Interactable>();
        if (interactable == null)
            interactable = Undo.AddComponent<Interactable>(lumen);
        interactable.promptText = prompt;
        interactable.dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(DialogueAssetPath);
        if (interactable.dialogue == null)
            Debug.LogWarning("Lumen_Intro não existe. Rode 'Criar Falas do Lumen' primeiro.");

        EditorSceneManager.MarkSceneDirty(lumen.scene);
        WarnIfTmpFontMissing();
        Debug.Log("Arcano Lumen configurado.");
    }

    [MenuItem("BipRPG/Aula 2/Preparar Combate")]
    public static void PrepararCombate()
    {
        GameObject player = FindPlayer();
        if (player == null)
            return;

        int enemyLayer = EnsureLayer("Enemy");
        if (enemyLayer < 0)
        {
            Debug.LogError("Não foi possível criar a layer Enemy. Libere um slot de layer e tente novamente.");
            return;
        }

        CharacterController characterController = player.GetComponent<CharacterController>();
        float chestHeight = characterController != null ? characterController.height * 0.65f : 1.2f;
        Transform hitPoint = GetOrCreatePoint(player.transform, "HitPoint", new Vector3(0f, chestHeight, 1f));
        Transform firePoint = GetOrCreatePoint(player.transform, "FirePoint", new Vector3(0f, chestHeight, 0.55f));
        GameObject pulsePrefab = CreatePulsePrefab();

        Animator animator = player.GetComponent<Animator>();
        if (animator == null)
            animator = player.GetComponentInChildren<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(player);

        PlayerCombat combat = player.GetComponentInChildren<PlayerCombat>(true);
        if (combat == null)
            combat = Undo.AddComponent<PlayerCombat>(animator.gameObject);
        combat.animator = animator;
        combat.hitPoint = hitPoint;
        combat.firePoint = firePoint;
        combat.lightPulsePrefab = pulsePrefab;
        combat.enemyLayers = 1 << enemyLayer;
        if (combat.GetComponent<LightBeam>() == null)
            Undo.AddComponent<LightBeam>(combat.gameObject);

        ConfigureAttackAnimation(animator);
        EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("Combate da Aula 2 preparado. O Animator e PlayerCombat estão no mesmo objeto.");
    }

    [MenuItem("BipRPG/Aula 2/Criar Dummy")]
    public static void CriarDummy()
    {
        int enemyLayer = EnsureLayer("Enemy");
        if (enemyLayer < 0)
        {
            Debug.LogError("Não foi possível criar a layer Enemy. Libere um slot de layer e tente novamente.");
            return;
        }

        GameObject dummy = GameObject.Find("Dummy_Treino");
        if (dummy == null)
        {
            dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dummy.name = "Dummy_Treino";
            Undo.RegisterCreatedObjectUndo(dummy, "Criar Dummy de treino");
        }

        dummy.transform.position = new Vector3(0f, 1f, 5f);
        dummy.layer = enemyLayer;
        Health health = dummy.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(dummy);
        Undo.RecordObject(health, "Configurar vida do Dummy");
        health.maxHealth = 60;

        if (dummy.GetComponent<DisableOnDeath>() == null)
            Undo.AddComponent<DisableOnDeath>(dummy);

        EditorSceneManager.MarkSceneDirty(dummy.scene);
        Debug.Log("Dummy de treino criado na Vila, na layer Enemy, com 60 de vida.");
    }

    private static GameObject FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            Debug.LogError("Não encontrei um objeto com a tag Player. Configure o Bip primeiro.");
        return player;
    }

    internal static Canvas GetOrCreateCanvas(string canvasName)
    {
        Canvas canvas = null;
        foreach (Canvas candidate in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (candidate.name == canvasName && candidate.renderMode != RenderMode.WorldSpace)
            {
                canvas = candidate;
                break;
            }
        }
        if (canvas != null)
        {
            // O Canvas de tela controla seu próprio RectTransform em execução.
            return canvas;
        }

        GameObject canvasObject = new GameObject(canvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas");
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static GameObject FindOrCreateChild(Transform parent, string name, params System.Type[] components)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.gameObject;

        GameObject child = new GameObject(name, components);
        child.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(child, "Criar " + name);
        return child;
    }

    internal static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, float fontSize)
    {
        GameObject textObject = FindOrCreateChild(parent, name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = (RectTransform)textObject.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        if (text == null)
            text = Undo.AddComponent<TextMeshProUGUI>(textObject);
        if (text.font == null && TMP_Settings.instance != null)
            text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Left;
        text.text = string.Empty;
        return text;
    }

    private static Image GetOrAddImage(GameObject target)
    {
        Image image = target.GetComponent<Image>();
        if (image == null)
            image = Undo.AddComponent<Image>(target);
        return image;
    }

    private static void WarnIfTmpFontMissing()
    {
        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
            Debug.LogWarning("Importe TMP Essential Resources em Window > TextMeshPro > Import TMP Essential Resources para exibir os textos.");
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static Transform GetOrCreatePoint(Transform parent, string name, Vector3 localPosition)
    {
        Transform point = parent.Find(name);
        if (point == null)
        {
            GameObject child = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(child, "Criar " + name);
            child.transform.SetParent(parent, false);
            point = child.transform;
        }

        point.localPosition = localPosition;
        point.localRotation = Quaternion.identity;
        return point;
    }

    private static GameObject CreatePulsePrefab()
    {
        EnsureFolder(PrefabsFolder);
        EnsureFolder(MaterialsFolder);
        Material material = GetOrCreatePulseMaterial();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PulsePrefabPath);
        if (prefab != null)
            return prefab;

        GameObject pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pulse.name = "LightPulse";
        pulse.transform.localScale = Vector3.one * 0.4f;
        pulse.GetComponent<Renderer>().sharedMaterial = material;
        SphereCollider collider = pulse.GetComponent<SphereCollider>();
        collider.isTrigger = true;
        Rigidbody body = pulse.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        LightPulse projectile = pulse.AddComponent<LightPulse>();
        projectile.enemyLayers = 1 << LayerMask.NameToLayer("Enemy");

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(pulse, PulsePrefabPath);
        Object.DestroyImmediate(pulse);
        return savedPrefab;
    }

    private static Material GetOrCreatePulseMaterial()
    {
        const string materialPath = MaterialsFolder + "/LightPulse.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
        {
            Debug.LogError("Não foi possível encontrar um shader para o material do Pulso de Luz.");
            return null;
        }

        material = new Material(shader);
        material.name = "LightPulse";
        material.color = Color.cyan;
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.cyan * 2f);
        }
        AssetDatabase.CreateAsset(material, materialPath);
        return material;
    }

    private static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0)
            return existing;

        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0)
            return -1;

        SerializedObject manager = new SerializedObject(assets[0]);
        SerializedProperty layers = manager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                manager.ApplyModifiedProperties();
                return i;
            }
        }
        return -1;
    }

    private static void ConfigureAttackAnimation(Animator animator)
    {
        AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
        if (controller == null)
        {
            Debug.LogWarning("O Animator não usa um AnimatorController editável; o trigger Attack não foi configurado.");
            return;
        }

        bool hasAttack = false;
        foreach (AnimatorControllerParameter parameter in controller.parameters)
        {
            if (parameter.name == "Attack" && parameter.type == AnimatorControllerParameterType.Trigger)
                hasAttack = true;
        }
        if (!hasAttack)
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimationClip attackClip = FindClip(animator.gameObject, "attack", "atk", "golpe");
        if (attackClip == null)
        {
            Debug.LogWarning("Clipe de ataque não encontrado. O trigger Attack foi criado; adicione o clipe e o Animation Event DealMeleeDamage manualmente.");
            return;
        }

        AnimatorStateMachine root = controller.layers[0].stateMachine;
        AnimatorState attackState = null;
        foreach (ChildAnimatorState child in root.states)
        {
            if (child.state.name == "Attack")
                attackState = child.state;
        }

        if (attackState == null)
            attackState = root.AddState("Attack");
        attackState.motion = attackClip;

        bool hasAttackTransition = false;
        foreach (AnimatorStateTransition transition in root.anyStateTransitions)
        {
            if (transition.destinationState == attackState)
                hasAttackTransition = true;
        }
        if (!hasAttackTransition)
        {
            AnimatorStateTransition enter = root.AddAnyStateTransition(attackState);
            enter.hasExitTime = false;
            enter.duration = 0.05f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        }

        AnimatorState defaultState = root.defaultState;
        if (defaultState != null && attackState.transitions.Length == 0)
        {
            AnimatorStateTransition exit = attackState.AddTransition(defaultState);
            exit.hasExitTime = true;
            exit.exitTime = 0.9f;
            exit.duration = 0.1f;
        }

        EditorUtility.SetDirty(controller);
    }

    private static AnimationClip FindClip(GameObject character, params string[] terms)
    {
        string[] modelGuids = AssetDatabase.FindAssets("t:Model");
        foreach (string guid in modelGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().Contains(character.name.ToLowerInvariant()))
                continue;

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                AnimationClip clip = asset as AnimationClip;
                if (clip == null)
                    continue;

                string clipName = clip.name.ToLowerInvariant();
                foreach (string term in terms)
                {
                    if (clipName.Contains(term))
                        return clip;
                }
            }
        }
        return null;
    }
}

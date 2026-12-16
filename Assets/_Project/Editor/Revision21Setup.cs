using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

public static class Revision21Setup
{
    private const string MainPath = "Assets/_Project/Scenes/Main.unity";
    private const string SentinelPath = "Assets/_Project/Prefabs/Characters/SentinelaRubra.prefab";
    private const string BipPath = "Assets/_Project/Prefabs/Characters/Bip.prefab";
    private const string BossPath = "Assets/_Project/Prefabs/Characters/Imperador_Rubro.prefab";

    [MenuItem("BipRPG/Revisão 2.1/Configurar HUD da cena")]
    public static void ConfigureHud()
    {
        Canvas hud = Aula2Setup.GetOrCreateCanvas("HUD");
        CampaignStatus status = hud.GetComponent<CampaignStatus>();
        if (status == null || status.bossBar == null)
        {
            Debug.LogError("HUD precisa de CampaignStatus e BossHealthBar configurados.");
            return;
        }

        RectTransform bar = status.bossBar.GetComponent<RectTransform>();
        Undo.RecordObject(bar, "Posicionar barra do Imperador");
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.8f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(600f, 28f);
        TextMeshProUGUI title = Aula2Setup.CreateText(bar, "BossName",
            new Vector2(0f, 1f), new Vector2(1f, 1f), 25f);
        Undo.RecordObject(title, "Nome da barra do Imperador");
        title.text = "IMPERADOR RUBRO";
        title.alignment = TextAlignmentOptions.Center;
        title.raycastTarget = false;
        RectTransform titleRect = title.rectTransform;
        Undo.RecordObject(titleRect, "Posicionar nome do Imperador");
        titleRect.sizeDelta = new Vector2(0f, 30f);
        titleRect.anchoredPosition = new Vector2(0f, 18f);
        Undo.RecordObject(status.bossBar, "Configurar interação da barra");
        status.bossBar.blocksRaycasts = false;
        status.bossBar.interactable = false;
        EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
    }

    [MenuItem("BipRPG/Revisão 2.1/Preparar prefab da sentinela")]
    public static void ConfigureSentinelPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPath) == null)
            throw new InvalidOperationException("Prefab da sentinela não encontrado.");
        GameObject root = PrefabUtility.LoadPrefabContents(SentinelPath);
        try
        {
            if (root.GetComponent<SentinelHealthDisplay>() == null)
            {
                Undo.AddComponent<SentinelHealthDisplay>(root);
                PrefabUtility.SaveAsPrefabAsset(root, SentinelPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static void BatchStage1()
    {
        ConfigureSentinelPrefab();
        Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        ConfigureHud();
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Não foi possível salvar a HUD da Main.");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("BipRPG/Revisão 2.1/Configurar alerta do pátio")]
    public static void ConfigurePatrolAlert()
    {
        if (GameObject.Find("AetherWorldExpansion") != null)
        {
            Debug.LogWarning("A expansão já possui grupos de alerta por área; a configuração antiga foi ignorada.");
            return;
        }
        GameObject patio = GameObject.Find("Zona2_Patio");
        Transform patrol = patio != null ? patio.transform.Find("Sentinelas_Rubras") : null;
        if (patrol == null)
        {
            Debug.LogError("Grupo de sentinelas do pátio não encontrado.");
            return;
        }
        SentinelAlertGroup group = patrol.GetComponent<SentinelAlertGroup>();
        if (group == null)
            group = Undo.AddComponent<SentinelAlertGroup>(patrol.gameObject);
        foreach (SentinelAI sentinel in patrol.GetComponentsInChildren<SentinelAI>(true))
        {
            Undo.RecordObject(sentinel, "Ligar alerta da patrulha");
            sentinel.alertGroup = group;
            PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel);
        }
        EditorSceneManager.MarkSceneDirty(patrol.gameObject.scene);
    }

    public static void BatchStage3()
    {
        Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        ConfigurePatrolAlert();
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Não foi possível salvar o alerta das sentinelas.");
        AssetDatabase.SaveAssets();
    }

    public static void ConfigureBossDimensions(GameObject boss, float bipHeight)
    {
        Transform model = boss.transform.Find("Model");
        CapsuleCollider capsule = boss.GetComponent<CapsuleCollider>();
        NavMeshAgent agent = boss.GetComponent<NavMeshAgent>();
        if (model == null || capsule == null || agent == null || bipHeight <= 0f)
            throw new InvalidOperationException("Imperador precisa de modelo, cápsula e agente válidos.");
        Bounds before = VisualBounds(model);
        if (before.size.y < 0.01f)
            throw new InvalidOperationException("Altura visual do Imperador inválida.");
        float factor = bipHeight * 5f / before.size.y;
        Undo.RecordObjects(new UnityEngine.Object[] { model, capsule, agent }, "Ajustar altura do Imperador");
        model.localScale *= factor;
        Bounds after = VisualBounds(model);
        model.position += Vector3.up * (before.min.y - after.min.y);
        after = VisualBounds(model);
        float previousRadius = agent.radius;
        capsule.radius = Mathf.Min(after.size.y * 0.5f, capsule.radius * factor);
        capsule.height = after.size.y;
        capsule.center = boss.transform.InverseTransformPoint(after.center);
        agent.radius = Mathf.Min(after.size.y * 0.5f, previousRadius * factor);
        agent.height = after.size.y;
        agent.stoppingDistance += agent.radius - previousRadius;
        agent.agentTypeID = Revision22Setup.EnsureBossAgent(agent.radius, agent.height);
        Revision22Setup.AlignBossVisual(boss);
        Debug.Log($"Revisão 2.1: Bip={bipHeight:F3}m, Imperador antes={before.size.y:F3}m, depois={after.size.y:F3}m, raio={agent.radius:F3}m.");
    }

    private static Bounds VisualBounds(Transform model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            throw new InvalidOperationException("Modelo sem Renderer: " + model.name);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    [MenuItem("BipRPG/Revisão 2.1/Ajustar altura do Imperador")]
    public static void ConfigureBossPrefab()
    {
        GameObject bip = PrefabUtility.LoadPrefabContents(BipPath);
        GameObject boss = null;
        try
        {
            float bipHeight = VisualBounds(bip.transform.Find("Model")).size.y;
            boss = PrefabUtility.LoadPrefabContents(BossPath);
            ConfigureBossDimensions(boss, bipHeight);
            PrefabUtility.SaveAsPrefabAsset(boss, BossPath);
        }
        finally
        {
            if (boss != null)
                PrefabUtility.UnloadPrefabContents(boss);
            PrefabUtility.UnloadPrefabContents(bip);
        }
    }

    public static void BatchStage5()
    {
        ConfigureBossPrefab();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("BipRPG/Revisão 2.1/Configurar ritmo do Imperador")]
    public static void ConfigureBossPacing()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BossPath);
        try
        {
            BossController boss = root.GetComponent<BossController>();
            if (boss == null)
                throw new InvalidOperationException("Prefab do Imperador sem BossController.");
            Undo.RecordObject(boss, "Configurar ritmo do Imperador");
            if (Mathf.Approximately(boss.chargeCooldown, 6f))
                boss.chargeCooldown = 4f;
            if (Mathf.Approximately(boss.spikeCooldown, 8f))
                boss.spikeCooldown = 6f;
            if (Mathf.Approximately(boss.awakenTime, 2f))
                boss.awakenTime = 1.5f;
            if (root.GetComponent<BossTelegraph>() == null)
                Undo.AddComponent<BossTelegraph>(root);
            PrefabUtility.SaveAsPrefabAsset(root, BossPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static void BatchStage6()
    {
        ConfigureBossPacing();
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Characters/FBX_Animados/Imperdor_Rubro_Animation" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    Debug.Log($"Clipe do Imperador: {clip.name}, {clip.length:F3}s, {path}");
                if (asset is Avatar avatar)
                    Debug.Log($"Avatar do Imperador: {avatar.name}, válido={avatar.isValid}, humanoide={avatar.isHuman}, {path}");
            }
        }
        AssetDatabase.SaveAssets();
    }

    public static void BatchFinalize()
    {
        Scene main = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        ConfigureHud();
        if (main.isDirty && !EditorSceneManager.SaveScene(main))
            throw new InvalidOperationException("Não foi possível salvar a Main.");
        InspectScene(main);
        Scene showcase = EditorSceneManager.OpenScene("Assets/_Project/Scenes/CharacterShowcase.unity", OpenSceneMode.Single);
        InspectScene(showcase);
        AssetDatabase.SaveAssets();
    }

    private static void InspectScene(Scene scene)
    {
        Debug.Log($"Revisão 2.1: inspecionando {scene.path}.");
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (BossController boss in root.GetComponentsInChildren<BossController>(true))
            {
                Transform model = boss.transform.Find("Model");
                if (model != null)
                    Debug.Log($"Cena {scene.name}: altura do Imperador={VisualBounds(model).size.y:F3}m; Animator={boss.animator != null}; agente={boss.agent != null}.");
            }
            foreach (PlayerCombat player in root.GetComponentsInChildren<PlayerCombat>(true))
            {
                Transform model = player.transform.Find("Model");
                if (model != null)
                    Debug.Log($"Cena {scene.name}: altura do Bip={VisualBounds(model).size.y:F3}m; FirePoint={player.firePoint != null}; LightPulse={player.lightPulsePrefab != null}.");
            }
        }
    }
}

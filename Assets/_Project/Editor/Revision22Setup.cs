using System;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Revision22Setup
{
    private const string BipPath = "Assets/_Project/Prefabs/Characters/Bip.prefab";
    private const string BossPath = "Assets/_Project/Prefabs/Characters/Imperador_Rubro.prefab";
    private const string PulsePath = "Assets/_Project/Prefabs/LightPulse.prefab";
    private const string MainPath = "Assets/_Project/Scenes/Main.unity";
    private const string BossAgentName = "Imperador Rubro";

    [MenuItem("BipRPG/Revisão 2.2/Ajustar contato de Bip")]
    public static void ConfigurePlayerContact()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BipPath);
        try
        {
            CharacterController controller = root.GetComponent<CharacterController>();
            if (controller == null)
                throw new InvalidOperationException("Prefab Bip precisa de CharacterController.");
            Undo.RecordObject(controller, "Ajustar contato de Bip");
            controller.skinWidth = Mathf.Max(0.01f, controller.radius * 0.1f);
            PrefabUtility.SaveAsPrefabAsset(root, BipPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static void BatchPlayerContact()
    {
        ConfigurePlayerContact();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("BipRPG/Revisão 2.2/Preparar habilidade LightBeam")]
    public static void ConfigurePlayerBeam()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BipPath);
        try
        {
            if (root.GetComponent<PlayerCombat>() == null)
                throw new InvalidOperationException("Prefab Bip precisa de PlayerCombat.");
            if (root.GetComponent<LightBeam>() == null)
            {
                Undo.AddComponent<LightBeam>(root);
                PrefabUtility.SaveAsPrefabAsset(root, BipPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static void BatchBeam()
    {
        ConfigurePlayerBeam();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("BipRPG/Revisão 2.2/Configurar barra de energia")]
    public static void ConfigureEnergyHud()
    {
        Canvas hud = Aula2Setup.GetOrCreateCanvas("HUD");
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        LightBeam beam = player != null ? player.GetComponentInChildren<LightBeam>(true) : null;
        if (beam == null)
        {
            Debug.LogError("Bip precisa de LightBeam antes de configurar a barra de energia.");
            return;
        }
        Transform existing = hud.transform.Find("LightBeamEnergyBar");
        GameObject bar;
        if (existing == null)
        {
            bar = new GameObject("LightBeamEnergyBar", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            Undo.RegisterCreatedObjectUndo(bar, "Criar barra de energia");
            bar.transform.SetParent(hud.transform, false);
            RectTransform rect = (RectTransform)bar.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(32f, -72f);
            rect.sizeDelta = new Vector2(320f, 26f);
            Image background = bar.GetComponent<Image>();
            background.color = new Color(0.04f, 0.1f, 0.16f, 0.9f);
            background.raycastTarget = false;

            GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(fillObject, "Criar preenchimento de energia");
            fillObject.transform.SetParent(bar.transform, false);
            RectTransform fillRect = (RectTransform)fillObject.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);
            fillObject.GetComponent<Image>().raycastTarget = false;

            TextMeshProUGUI label = Aula2Setup.CreateText(bar.transform, "Label", Vector2.zero, Vector2.one, 17f);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.color = Color.white;
        }
        else
            bar = existing.gameObject;

        LightBeamEnergyBar view = bar.GetComponent<LightBeamEnergyBar>();
        if (view == null)
            view = Undo.AddComponent<LightBeamEnergyBar>(bar);
        Undo.RecordObject(view, "Ligar barra de energia");
        view.beam = beam;
        view.visibility = bar.GetComponent<CanvasGroup>();
        Transform fill = bar.transform.Find("Fill");
        Transform title = bar.transform.Find("Label");
        view.fill = fill != null ? fill.GetComponent<Image>() : null;
        view.label = title != null ? title.GetComponent<TMP_Text>() : null;
        EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
    }

    public static void BatchEnergyHud()
    {
        Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        ConfigureEnergyHud();
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Não foi possível salvar a barra de energia.");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("BipRPG/Revisão 2.2/Preparar projétil LightPulse")]
    public static void ConfigurePulsePrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PulsePath);
        try
        {
            LightPulse pulse = root.GetComponent<LightPulse>();
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (pulse == null || enemyLayer < 0)
                throw new InvalidOperationException("Projétil e layer Enemy são necessários.");
            if (pulse.enemyLayers.value == 0)
            {
                Undo.RecordObject(pulse, "Definir alvos do Pulso");
                pulse.enemyLayers = 1 << enemyLayer;
                PrefabUtility.SaveAsPrefabAsset(root, PulsePath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static void BatchPulse()
    {
        ConfigurePulsePrefab();
        AssetDatabase.SaveAssets();
    }

    public static int EnsureBossAgent(float radius, float height)
    {
        UnityEngine.Object settingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0];
        SerializedObject settings = new SerializedObject(settingsAsset);
        SerializedProperty names = settings.FindProperty("m_SettingNames");
        SerializedProperty agents = settings.FindProperty("m_Settings");
        for (int i = 0; i < names.arraySize; i++)
            if (names.GetArrayElementAtIndex(i).stringValue == BossAgentName)
                return agents.GetArrayElementAtIndex(i).FindPropertyRelative("agentTypeID").intValue;

        Undo.RecordObject(settingsAsset, "Criar agente do Imperador");
        int id = NavMesh.CreateSettings().agentTypeID;
        settings.Update();
        names = settings.FindProperty("m_SettingNames");
        agents = settings.FindProperty("m_Settings");
        for (int i = 0; i < agents.arraySize; i++)
        {
            SerializedProperty agent = agents.GetArrayElementAtIndex(i);
            if (agent.FindPropertyRelative("agentTypeID").intValue != id)
                continue;
            names.GetArrayElementAtIndex(i).stringValue = BossAgentName;
            agent.FindPropertyRelative("agentRadius").floatValue = radius;
            agent.FindPropertyRelative("agentHeight").floatValue = height;
            settings.ApplyModifiedProperties();
            EditorUtility.SetDirty(settingsAsset);
            AssetDatabase.SaveAssets();
            return id;
        }
        throw new InvalidOperationException("Não foi possível configurar o agente do Imperador.");
    }

    public static void AlignBossVisual(GameObject boss)
    {
        Transform model = boss.transform.Find("Model");
        if (model == null)
            throw new InvalidOperationException("Imperador sem filho visual Model.");
        float bottom = float.PositiveInfinity;
        foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh mesh = new Mesh();
            try
            {
                renderer.BakeMesh(mesh);
                foreach (Vector3 vertex in mesh.vertices)
                    bottom = Mathf.Min(bottom, renderer.transform.TransformPoint(vertex).y);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }
        if (float.IsPositiveInfinity(bottom))
            throw new InvalidOperationException("Não foi possível medir a geometria do Imperador.");
        Undo.RecordObject(model, "Apoiar visual do Imperador");
        model.position += Vector3.up * (boss.transform.position.y - bottom);
        BossGrounding grounding = boss.GetComponent<BossGrounding>();
        if (grounding == null)
            grounding = Undo.AddComponent<BossGrounding>(boss);
        Undo.RecordObject(grounding, "Ligar apoio do Imperador");
        grounding.visual = model;
    }

    [MenuItem("BipRPG/Revisão 2.2/Preparar Imperador")]
    public static void ConfigureBossPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BossPath);
        try
        {
            NavMeshAgent agent = root.GetComponent<NavMeshAgent>();
            if (agent == null)
                throw new InvalidOperationException("Imperador sem NavMeshAgent.");
            int id = EnsureBossAgent(agent.radius, agent.height);
            Undo.RecordObject(agent, "Atribuir agente do Imperador");
            agent.agentTypeID = id;
            AlignBossVisual(root);
            PrefabUtility.SaveAsPrefabAsset(root, BossPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static void EnsureBossNavigation(GameObject forge, BossController boss)
    {
        if (forge == null || boss == null || boss.agent == null)
            throw new InvalidOperationException("Forja e agente do Imperador são necessários.");
        int id = EnsureBossAgent(boss.agent.radius, boss.agent.height);
        NavMeshSurface surface = null;
        foreach (NavMeshSurface candidate in forge.GetComponents<NavMeshSurface>())
            if (candidate.agentTypeID == id)
                surface = candidate;
        if (surface == null)
        {
            surface = Undo.AddComponent<NavMeshSurface>(forge);
            Undo.RecordObject(surface, "Configurar navegação do Imperador");
            surface.agentTypeID = id;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1;
        }
        Undo.RecordObject(boss.agent, "Atribuir navegação do Imperador");
        boss.agent.agentTypeID = id;
        PrefabUtility.RecordPrefabInstancePropertyModifications(boss.agent);
        string path = "Assets/_Project/Data/Main_NavMesh_Imperador.asset";
        if (surface.navMeshData == null)
        {
            NavMeshData existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (existing != null)
            {
                surface.navMeshData = existing;
                surface.AddData();
            }
            else
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                    throw new InvalidOperationException("Caminho da NavMesh do Imperador já está ocupado.");
                surface.BuildNavMesh();
                NavMeshData baked = surface.navMeshData;
                if (baked == null)
                    throw new InvalidOperationException("Falha ao gerar NavMesh do Imperador.");
                surface.RemoveData();
                baked.name = "Main_NavMesh_Imperador";
                AssetDatabase.CreateAsset(baked, path);
                surface.navMeshData = baked;
                surface.AddData();
            }
        }
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = id, areaMask = boss.agent.areaMask };
        if (!NavMesh.SamplePosition(boss.transform.position, out NavMeshHit nearest, 3f, filter))
            throw new InvalidOperationException("NavMesh do Imperador não cobre sua posição inicial.");
        Debug.Log($"Imperador: tipo={id}, posição navegável={nearest.position}, raio={boss.agent.radius:F2}, altura={boss.agent.height:F2}.");
        EditorSceneManager.MarkSceneDirty(forge.scene);
    }

    public static void BatchBoss()
    {
        ConfigureBossPrefab();
        Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        GameObject forge = GameObject.Find("Zona3_Forja");
        BossController boss = UnityEngine.Object.FindAnyObjectByType<BossController>();
        EnsureBossNavigation(forge, boss);
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Não foi possível salvar a navegação da Main.");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("BipRPG/Revisão 2.2/Preparar navegação da demonstração")]
    public static void EnsureShowcaseNavigation()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/_Project/Scenes/CharacterShowcase.unity")
        {
            Debug.LogError("Abra CharacterShowcase antes de preparar sua navegação.");
            return;
        }
        GameObject navRoot = GameObject.Find("NavMeshSurface");
        BossController boss = UnityEngine.Object.FindAnyObjectByType<BossController>();
        if (navRoot == null || boss == null || boss.agent == null)
            throw new InvalidOperationException("Demonstração sem superfície ou Imperador.");
        int id = EnsureBossAgent(boss.agent.radius, boss.agent.height);
        NavMeshSurface surface = null;
        foreach (NavMeshSurface candidate in navRoot.GetComponents<NavMeshSurface>())
            if (candidate.agentTypeID == id)
                surface = candidate;
        if (surface == null)
        {
            surface = Undo.AddComponent<NavMeshSurface>(navRoot);
            Undo.RecordObject(surface, "Navegação do Imperador na demonstração");
            surface.agentTypeID = id;
            surface.collectObjects = CollectObjects.Volume;
            surface.center = new Vector3(0f, 4f, 0f);
            surface.size = new Vector3(40f, 16f, 40f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1;
        }
        Undo.RecordObject(boss.agent, "Atribuir agente da demonstração");
        boss.agent.agentTypeID = id;
        PrefabUtility.RecordPrefabInstancePropertyModifications(boss.agent);
        const string path = "Assets/_Project/Data/Showcase_NavMesh_Imperador.asset";
        if (surface.navMeshData == null)
        {
            NavMeshData existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (existing != null)
            {
                surface.navMeshData = existing;
                surface.AddData();
            }
            else
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                    throw new InvalidOperationException("Caminho da NavMesh da demonstração já ocupado.");
                surface.BuildNavMesh();
                NavMeshData data = surface.navMeshData;
                if (data == null)
                    throw new InvalidOperationException("Falha no Bake do Imperador na demonstração.");
                surface.RemoveData();
                data.name = "Showcase_NavMesh_Imperador";
                AssetDatabase.CreateAsset(data, path);
                surface.navMeshData = data;
                surface.AddData();
            }
        }
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = id, areaMask = boss.agent.areaMask };
        if (!NavMesh.SamplePosition(boss.transform.position, out NavMeshHit hit, 3f, filter))
            throw new InvalidOperationException("NavMesh da demonstração não cobre o Imperador.");
        Debug.Log($"Demonstração: Imperador encontra NavMesh em {hit.position}.");
        EditorSceneManager.MarkSceneDirty(scene);
    }

    public static void BatchShowcaseNavigation()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/CharacterShowcase.unity", OpenSceneMode.Single);
        EnsureShowcaseNavigation();
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Não foi possível salvar a demonstração.");
        AssetDatabase.SaveAssets();
    }
}

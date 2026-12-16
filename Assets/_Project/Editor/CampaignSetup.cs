using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class CampaignSetup
{
    private const string MainPath = "Assets/_Project/Scenes/Main.unity";
    private const string Prefabs = "Assets/_Project/Prefabs/Characters/";

    public static void IntegrarEmBatch()
    {
        Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        Integrar();
        if (!scene.isDirty || !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("A montagem da Main não foi salva.");
        ConfigurarCenas();
    }

    [MenuItem("BipRPG/Revisão 1.0/Configurar cenas do build")]
    public static void ConfigurarCenas()
    {
        Aula3Setup.AdicionarMainAoBuild();
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Select(entry =>
            entry.path == "Assets/Scenes/SampleScene.unity"
                ? new EditorBuildSettingsScene(entry.path, false)
                : entry).ToArray();
    }

    [MenuItem("BipRPG/Revisão 1.0/Integrar campanha Main")]
    public static void Integrar()
    {
        if (GameObject.Find("AetherWorldExpansion") != null)
        {
            Debug.LogWarning("A campanha expandida já está montada; a integração antiga foi ignorada para preservar navegação e patrulhas.");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != MainPath || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Abra Main em modo de edição para integrar a campanha.");
            return;
        }

        GameObject village = FindRoot(scene, "Zona1_Vila");
        GameObject patio = FindRoot(scene, "Zona2_Patio");
        GameObject forge = FindRoot(scene, "Zona3_Forja");
        if (village == null || patio == null || forge == null ||
            TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
        {
            Debug.LogError("A Main precisa das três zonas e dos recursos essenciais do TextMesh Pro.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        GameObject lumenPrefab = RequirePrefab("Arcano_Lumen");
        GameObject bossPrefab = RequirePrefab("Imperador_Rubro");
        GameObject sentinelPrefab = RequirePrefab("SentinelaRubra");
        GameObject spikes = RequirePrefab("SpikeMarker");
        GameObject core = RequirePrefab("Nucleo");
        Camera camera = Camera.main;
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        int group = Undo.GetCurrentGroup();

        if (player == null)
            player = CreateInstance(RequirePrefab("Bip"), scene, new Vector3(0f, 0f, -12f));
        if (camera == null || player.scene != scene || camera.gameObject.scene != scene ||
            playerLayer < 0 || enemyLayer < 0 || player.GetComponent<PlayerMovement>() == null ||
            player.GetComponent<PlayerCombat>() == null || player.GetComponent<Health>() == null)
        {
            Debug.LogError("Confira o prefab Bip, a Main Camera e as layers Player/Enemy na Main.");
            return;
        }

        Undo.SetCurrentGroupName("Integrar campanha BipRPG");
        SetLayer(player, playerLayer);
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        Animator animator = player.GetComponentInChildren<Animator>();
        Undo.RecordObjects(new UnityEngine.Object[] { movement, combat, camera.transform }, "Ligar Bip e câmera");
        movement.cam = camera.transform;
        movement.animator = animator;
        combat.animator = animator;
        combat.enemyLayers = 1 << enemyLayer;
        BipCamera follow = GetOrAdd<BipCamera>(camera.gameObject);
        follow.target = player.transform;
        camera.transform.SetPositionAndRotation(player.transform.position + follow.offset,
            Quaternion.LookRotation(Vector3.up * follow.targetHeight - follow.offset));
        CharacterShowcaseBootstrap progression = GetOrAdd<CharacterShowcaseBootstrap>(player);
        progression.startWithPulse = false;
        RecordPrefab(movement, combat, progression);

        GameObject lumen = FindRoot(scene, "Arcano_Lumen") ??
            CreateInstance(lumenPrefab, scene, new Vector3(-3f, 0f, -7f));
        Aula2Setup.CriarFalasDoLumen();
        if (UnityEngine.Object.FindAnyObjectByType<DialogueUI>(FindObjectsInactive.Include) == null)
            Aula2Setup.CriarCaixaDeDialogo();
        GameObject previous = Selection.activeGameObject;
        Selection.activeGameObject = lumen;
        try
        {
            Aula2Setup.ConfigurarLumen();
        }
        finally
        {
            Selection.activeGameObject = previous;
        }
        Rigidbody triggerBody = GetOrAdd<Rigidbody>(lumen);
        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;
        RecordPrefab(triggerBody, lumen.GetComponent<Interactable>(), lumen.GetComponent<SphereCollider>());

        Aula3Setup.PrepararNavMeshDoPatio();
        if (patio.transform.Find("Waypoints_Patrulha") == null)
            Aula3Setup.CriarWaypoints();
        if (patio.transform.Find("Sentinelas_Rubras") == null)
            Aula3Setup.CriarPatrulhaDeSentinelas();
        Transform patrol = patio.transform.Find("Sentinelas_Rubras");
        if (patrol != null && patrol.GetComponent<SentinelAlertGroup>() == null)
            Revision21Setup.ConfigurePatrolAlert();
        foreach (SentinelAI sentinel in patio.GetComponentsInChildren<SentinelAI>(true))
        {
            Undo.RecordObject(sentinel, "Ligar Sentinela à campanha");
            sentinel.player = player.transform;
            if (sentinel.animator == null)
                sentinel.animator = sentinel.GetComponentInChildren<Animator>();
            SetLayer(sentinel.gameObject, enemyLayer);
            GetOrAdd<DisableOnDeath>(sentinel.gameObject);
            RecordPrefab(sentinel);
        }

        BossController boss = UnityEngine.Object.FindAnyObjectByType<BossController>(FindObjectsInactive.Include);
        bool newBoss = boss == null;
        if (newBoss)
            boss = CreateInstance(bossPrefab, scene, new Vector3(0f, 0f, 89f)).GetComponent<BossController>();
        Undo.RecordObject(boss, "Ligar referências do Imperador");
        boss.player = player.transform;
        boss.health = boss.GetComponent<Health>();
        boss.agent = boss.GetComponent<NavMeshAgent>();
        boss.animator = boss.GetComponentInChildren<Animator>();
        boss.spikeMarkerPrefab = spikes;
        boss.sentinelPrefab = sentinelPrefab;
        boss.corePrefab = core;
        if (newBoss || boss.wakeDistance <= 0f)
        {
            boss.wakeDistance = 14f;
            boss.requireLightPulse = true;
        }
        if (boss.summonPoints == null || boss.summonPoints.Length == 0)
            boss.summonPoints = new[] { Point(forge.transform, "BossSummonPoint_Left", new Vector3(-5f, 0f, 83f)),
                                        Point(forge.transform, "BossSummonPoint_Right", new Vector3(5f, 0f, 83f)) };
        SetLayer(boss.gameObject, enemyLayer);
        RecordPrefab(boss);

        ConfigureHud(player.GetComponent<Health>(), boss);
        FitFloorCollider(village.transform.Find("Praca_Central"));
        FitFloorCollider(forge.transform.Find("Arena_Forja"));
        NavMeshSurface patioSurface = patio.GetComponent<NavMeshSurface>();
        NavMeshSurface forgeSurface = GetOrAdd<NavMeshSurface>(forge);
        forgeSurface.collectObjects = CollectObjects.Children;
        forgeSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        Bake(patioSurface, "Main_NavMesh_Patio");
        Bake(forgeSurface, "Main_NavMesh_Forja");
        Revision22Setup.EnsureBossNavigation(forge, boss);
        foreach (NavMeshAgent agent in patio.GetComponentsInChildren<NavMeshAgent>(true))
            PositionOnMesh(agent.transform, agent);
        PositionOnMesh(boss.transform, boss.agent);
        foreach (Transform point in boss.summonPoints)
            if (point != null)
                PositionOnHumanoidMesh(point);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        Debug.Log("Campanha integrada. Confira o Console e salve a Main com Ctrl+S.");
    }

    private static void ConfigureHud(Health player, BossController boss)
    {
        Canvas hud = Aula2Setup.GetOrCreateCanvas("HUD");
        if (hud.transform.Find("HealthBar") == null)
            Aula2Setup.CriarBarraDeVida();

        CampaignStatus status = GetOrAdd<CampaignStatus>(hud.gameObject);
        status.player = player;
        status.boss = boss;
        if (status.bossBar == null)
        {
            HealthBar bar = Aula2Setup.CriarBarra(boss.health, "BossHealthBar", new Color(0.85f, 0.16f, 0.23f), true);
            status.bossBar = GetOrAdd<CanvasGroup>(bar.gameObject);
            status.bossBar.alpha = 0f;
        }
        if (status.message == null)
        {
            TextMeshProUGUI label = Aula2Setup.CreateText(hud.transform, "CampaignMessage",
                new Vector2(0.25f, 0.86f), new Vector2(0.75f, 0.94f), 27f);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            status.message = label;
        }
        if (status.bossBar != null && status.bossBar.transform.Find("BossName") == null)
            Revision21Setup.ConfigureHud();
        if (player != null && player.GetComponent<LightBeam>() != null)
            Revision22Setup.ConfigureEnergyHud();
    }

    private static void Bake(NavMeshSurface surface, string assetName)
    {
        Undo.RecordObject(surface, "Gravar NavMesh");
        NavMeshData previous = surface.navMeshData;
        string path = $"Assets/_Project/Data/{assetName}.asset";
        NavMeshData persistent = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (persistent == null && AssetDatabase.LoadMainAssetAtPath(path) != null)
            throw new InvalidOperationException("Caminho reservado para NavMesh já ocupado: " + path);
        surface.navMeshData = null;
        surface.BuildNavMesh();
        NavMeshData baked = surface.navMeshData;
        if (baked == null)
        {
            surface.navMeshData = previous;
            throw new InvalidOperationException("Falha no Bake de " + surface.name);
        }

        surface.RemoveData();
        if (persistent == null)
        {
            baked.name = assetName;
            AssetDatabase.CreateAsset(baked, path);
            persistent = baked;
        }
        else
        {
            Undo.RecordObject(persistent, "Atualizar dados da NavMesh");
            EditorUtility.CopySerialized(baked, persistent);
            persistent.name = assetName;
            EditorUtility.SetDirty(persistent);
        }
        surface.navMeshData = persistent;
        surface.AddData();
        AssetDatabase.SaveAssetIfDirty(persistent);
    }

    private static void FitFloorCollider(Transform floor)
    {
        if (floor == null || !floor.TryGetComponent(out MeshFilter mesh) ||
            !floor.TryGetComponent(out CapsuleCollider capsule))
            return;

        // A cápsula fica alta demais em cilindros achatados com escala não uniforme.
        MeshCollider collider = GetOrAdd<MeshCollider>(floor.gameObject);
        collider.sharedMesh = mesh.sharedMesh;
        Undo.RecordObject(capsule, "Ajustar colisão do piso");
        capsule.enabled = false;
    }

    private static void PositionOnMesh(Transform target, NavMeshAgent agent)
    {
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(target.position, out NavMeshHit hit, 2f, filter))
        {
            Debug.LogError($"{target.name} está sem NavMesh em até 2 m.", target);
            return;
        }
        if ((target.position - hit.position).sqrMagnitude > 0.0001f)
        {
            Undo.RecordObject(target, "Posicionar sobre NavMesh");
            target.position = hit.position;
            RecordPrefab(target);
        }
    }

    private static void PositionOnHumanoidMesh(Transform target)
    {
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        if (!NavMesh.SamplePosition(target.position, out NavMeshHit hit, 2f, filter))
        {
            Debug.LogWarning($"{target.name} está fora da NavMesh de sentinelas.", target);
            return;
        }
        Undo.RecordObject(target, "Posicionar invocação na NavMesh de sentinelas");
        target.position = hit.position;
        RecordPrefab(target);
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        return scene.GetRootGameObjects().FirstOrDefault(item => item.name == name);
    }

    private static GameObject RequirePrefab(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab");
        return prefab != null ? prefab : throw new InvalidOperationException("Prefab ausente: " + name);
    }

    private static GameObject CreateInstance(GameObject prefab, Scene scene, Vector3 position)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        Undo.RegisterCreatedObjectUndo(instance, "Instanciar " + instance.name);
        instance.transform.position = position;
        RecordPrefab(instance.transform);
        return instance;
    }

    private static Transform Point(Transform parent, string name, Vector3 position)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing;
        GameObject point = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(point, "Criar " + name);
        Undo.SetTransformParent(point.transform, parent, "Agrupar " + name);
        point.transform.position = position;
        return point.transform;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
            component = Undo.AddComponent<T>(target);
        Undo.RecordObject(component, "Configurar " + typeof(T).Name);
        return component;
    }

    private static void SetLayer(GameObject root, int layer)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.gameObject.layer == layer)
                continue;
            Undo.RecordObject(child.gameObject, "Atribuir layer");
            child.gameObject.layer = layer;
            RecordPrefab(child.gameObject);
        }
    }

    private static void RecordPrefab(params UnityEngine.Object[] objects)
    {
        foreach (UnityEngine.Object item in objects)
            if (item != null && PrefabUtility.IsPartOfPrefabInstance(item))
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }
}

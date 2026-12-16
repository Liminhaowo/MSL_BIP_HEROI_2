using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class Aula3Setup
{
    private const string PrefabsFolder = "Assets/_Project/Prefabs";
    private const string MaterialsFolder = "Assets/_Project/Materials";
    private const string SentinelPrefabPath = PrefabsFolder + "/SentinelaRubra.prefab";
    private const string CharacterSentinelPrefabPath = PrefabsFolder + "/Characters/SentinelaRubra.prefab";
    private const string SentinelMaterialPath = MaterialsFolder + "/SentinelaRubra.mat";
    private const string PatrolGroupName = "Sentinelas_Rubras";
    private const string WaypointGroupName = "Waypoints_Patrulha";

    private static readonly Vector3[] SentinelPositions =
    {
        new Vector3(-18f, 0f, 42f),
        new Vector3(-7f, 0f, 44f),
        new Vector3(7f, 0f, 44f),
        new Vector3(18f, 0f, 42f),
        new Vector3(-12f, 0f, 57f),
        new Vector3(12f, 0f, 57f)
    };

    [MenuItem("BipRPG/Aula 3/Abrir passagens do greybox")]
    public static void AbrirPassagens()
    {
        GameObject patio = GameObject.Find("Zona2_Patio");
        GameObject corredor = GameObject.Find("Corredor");
        GameObject forja = GameObject.Find("Zona3_Forja");
        if (patio == null || corredor == null || forja == null ||
            patio.transform.Find("Muro_Sul") == null || patio.transform.Find("Muro_Norte") == null ||
            corredor.transform.Find("Portao") == null || forja.transform.Find("Arena_Forja") == null)
        {
            Debug.LogError("Greybox incompleto: confira Pátio, Corredor, Forja, muros, portão e arena antes de abrir as passagens.");
            return;
        }

        AjustarBloco(patio.transform, "Muro_Sul", new Vector3(-14f, 1.5f, 35.5f), new Vector3(22f, 3f, 1f));
        AjustarBloco(patio.transform, "Muro_Sul_Direita", new Vector3(14f, 1.5f, 35.5f), new Vector3(22f, 3f, 1f));
        AjustarBloco(patio.transform, "Muro_Norte", new Vector3(-14f, 1.5f, 64.5f), new Vector3(22f, 3f, 1f));
        AjustarBloco(patio.transform, "Muro_Norte_Direita", new Vector3(14f, 1.5f, 64.5f), new Vector3(22f, 3f, 1f));
        AjustarBloco(corredor.transform, "Portao", new Vector3(0f, 3.5f, 65f), new Vector3(6f, 1f, 1f));
        AjustarBloco(corredor.transform, "Ponte_Forja", new Vector3(0f, -0.5f, 66f), new Vector3(6f, 1f, 4f));
        AjustarBloco(forja.transform, "Arena_Forja", new Vector3(0f, -0.5f, 82f), new Vector3(30f, 0.5f, 30f));
        EditorSceneManager.MarkSceneDirty(patio.scene);
        Debug.Log("Passagens abertas. Refaça o Bake da NavMesh depois de alterar a geometria.");
    }

    private static void AjustarBloco(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        Transform item = parent.Find(name);
        if (item == null)
        {
            GameObject created = GameObject.CreatePrimitive(PrimitiveType.Cube);
            created.name = name;
            Undo.RegisterCreatedObjectUndo(created, "Criar " + name);
            Undo.SetTransformParent(created.transform, parent, "Agrupar " + name);
            item = created.transform;
        }
        Undo.RecordObject(item, "Ajustar " + name);
        item.position = position;
        item.localScale = scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }

    [MenuItem("BipRPG/Aula 3/Adicionar Main ao Build Settings")]
    public static void AdicionarMainAoBuild()
    {
        const string path = "Assets/_Project/Scenes/Main.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
        {
            Debug.LogError("Salve primeiro a cena como " + path + ".");
            return;
        }
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(scene => scene.path == path);
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Main adicionada como primeira cena do Build Settings.");
    }

    [MenuItem("BipRPG/Aula 3/Preparar NavMesh do Pátio")]
    public static void PrepararNavMeshDoPatio()
    {
        GameObject patio = FindPatio();
        if (patio == null)
            return;

        Type surfaceType = FindNavMeshSurfaceType();
        if (surfaceType == null)
        {
            Debug.LogError("AI Navigation ainda não está resolvido. Abra Window > Package Manager e instale AI Navigation 2.0.17.");
            return;
        }

        Component surface = patio.GetComponent(surfaceType);
        if (surface == null)
            surface = Undo.AddComponent(patio, surfaceType);

        Undo.RecordObject(surface, "Configurar NavMesh do Pátio");
        if (!TrySetEnumProperty(surface, "collectObjects", "Children") ||
            !TrySetEnumProperty(surface, "useGeometry", "PhysicsColliders"))
        {
            Debug.LogError("A API do NavMeshSurface não expõe as propriedades esperadas de coleta e geometria.");
            return;
        }

        int obstacleCount = 0;
        foreach (Transform child in patio.GetComponentsInChildren<Transform>(true))
        {
            if (!child.name.StartsWith("Caixa_"))
                continue;

            NavMeshObstacle obstacle = child.GetComponent<NavMeshObstacle>();
            if (obstacle == null)
                obstacle = Undo.AddComponent<NavMeshObstacle>(child.gameObject);

            BoxCollider box = child.GetComponent<BoxCollider>();
            Undo.RecordObject(obstacle, "Configurar obstáculo da caixa");
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            if (box != null)
            {
                obstacle.size = box.size;
                obstacle.center = box.center;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(obstacle);
            obstacleCount++;
        }

        PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        EditorSceneManager.MarkSceneDirty(patio.scene);
        Selection.activeGameObject = patio;
        Debug.Log($"Pátio preparado com {obstacleCount} caixas. Salve a cena e clique em Bake no componente NavMeshSurface do Pátio.");
    }

    [MenuItem("BipRPG/Aula 3/Criar Waypoints")]
    public static void CriarWaypoints()
    {
        GameObject patio = FindPatio();
        if (patio == null)
            return;

        Transform group = FindOrCreateChild(patio.transform, WaypointGroupName);
        Vector3[] positions =
        {
            new Vector3(-20f, 0f, 42f),
            new Vector3(20f, 0f, 42f),
            new Vector3(20f, 0f, 58f),
            new Vector3(-20f, 0f, 58f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            Transform waypoint = FindOrCreateChild(group, $"Waypoint_{i + 1:00}");
            Undo.RecordObject(waypoint, "Posicionar waypoint");
            waypoint.position = positions[i];
            EditorUtility.SetDirty(waypoint);
        }

        EditorSceneManager.MarkSceneDirty(patio.scene);
        Debug.Log("Quatro waypoints foram criados no Pátio.");
    }

    [MenuItem("BipRPG/Aula 3/Criar Patrulha de Sentinelas")]
    public static void CriarPatrulhaDeSentinelas()
    {
        if (GameObject.Find("AetherWorldExpansion") != null)
        {
            Debug.LogWarning("A expansão do Pátio já usa grupos e patrulhas próprios; a montagem antiga foi ignorada.");
            return;
        }
        GameObject patio = FindPatio();
        if (patio == null)
            return;

        int enemyLayer = EnsureLayer("Enemy");
        if (enemyLayer < 0)
        {
            Debug.LogError("Não foi possível criar a layer Enemy. Libere um slot de layer e tente novamente.");
            return;
        }

        Transform waypointsGroup = patio.transform.Find(WaypointGroupName);
        if (waypointsGroup == null || waypointsGroup.childCount == 0)
        {
            Debug.LogError("Crie os waypoints antes de montar a patrulha.");
            return;
        }

        Transform[] waypoints = new Transform[waypointsGroup.childCount];
        for (int i = 0; i < waypoints.Length; i++)
            waypoints[i] = waypointsGroup.GetChild(i);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Não encontrei um objeto com a tag Player. Configure o Bip primeiro.");
            return;
        }

        GameObject prefab = CreateSentinelPrefab();
        if (prefab == null)
            return;
        Transform patrolGroup = FindOrCreateChild(patio.transform, PatrolGroupName);
        SentinelAlertGroup alertGroup = patrolGroup.GetComponent<SentinelAlertGroup>();
        if (alertGroup == null)
            alertGroup = Undo.AddComponent<SentinelAlertGroup>(patrolGroup.gameObject);

        for (int i = 0; i < SentinelPositions.Length; i++)
        {
            string sentinelName = $"Sentinela_{i + 1:00}";
            Transform existing = patrolGroup.Find(sentinelName);
            GameObject sentinel;
            if (existing != null)
            {
                sentinel = existing.gameObject;
            }
            else
            {
                sentinel = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (sentinel == null)
                {
                    Debug.LogError("Não foi possível instanciar o prefab Sentinela Rubra.");
                    return;
                }
                Undo.RegisterCreatedObjectUndo(sentinel, "Criar " + sentinelName);
                Undo.SetTransformParent(sentinel.transform, patrolGroup, "Agrupar " + sentinelName);
                sentinel.name = sentinelName;
                PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel);
            }

            Undo.RecordObject(sentinel.transform, "Posicionar Sentinela");
            sentinel.transform.position = SentinelPositions[i];
            SetLayerRecursively(sentinel.transform, enemyLayer);
            SentinelAI ai = sentinel.GetComponent<SentinelAI>();
            if (ai == null)
                ai = Undo.AddComponent<SentinelAI>(sentinel);
            Undo.RecordObject(ai, "Configurar Sentinela");
            ai.player = player.transform;
            ai.alertGroup = alertGroup;
            ai.patrolPoints = waypoints;
            ai.animator = sentinel.GetComponentInChildren<Animator>();

            NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                Undo.RecordObject(agent, "Configurar navegação");
                agent.speed = ai.patrolSpeed;
                agent.stoppingDistance = ai.stoppingDistance;
                PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
            }
            if (sentinel.GetComponent<Health>() != null && sentinel.GetComponent<DisableOnDeath>() == null)
                Undo.AddComponent<DisableOnDeath>(sentinel);
            PrefabUtility.RecordPrefabInstancePropertyModifications(sentinel.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
        }

        EditorSceneManager.MarkSceneDirty(patio.scene);
        Debug.Log("Patrulha criada com 6 Sentinelas Rubras.");
    }

    private static GameObject FindPatio()
    {
        GameObject patio = Selection.activeGameObject;
        if (patio == null || patio.name != "Zona2_Patio")
            patio = GameObject.Find("Zona2_Patio");

        if (patio == null)
            Debug.LogError("Não encontrei Zona2_Patio. Monte primeiro o greybox da Aula 1.");
        return patio;
    }

    private static Transform FindOrCreateChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
            return child;

        GameObject created = new GameObject(childName);
        Undo.RegisterCreatedObjectUndo(created, "Criar " + childName);
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    private static GameObject CreateSentinelPrefab()
    {
        GameObject characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterSentinelPrefabPath);
        if (characterPrefab != null && characterPrefab.GetComponent<SentinelAI>() != null &&
            characterPrefab.GetComponent<NavMeshAgent>() != null)
            return characterPrefab;

        EnsureFolder(PrefabsFolder);
        EnsureFolder(MaterialsFolder);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        if (prefab != null)
            return prefab;

        Material material = GetOrCreateSentinelMaterial();
        if (material == null)
            return null;

        GameObject sentinel = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        sentinel.name = "SentinelaRubra";
        sentinel.GetComponent<Renderer>().sharedMaterial = material;

        NavMeshAgent agent = sentinel.AddComponent<NavMeshAgent>();
        agent.speed = 2f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 1.5f;
        agent.radius = 0.45f;
        agent.height = 2f;
        agent.autoBraking = true;

        SentinelAI ai = sentinel.AddComponent<SentinelAI>();
        ai.patrolSpeed = 2f;
        ai.chaseSpeed = 4f;
        ai.stoppingDistance = 1.5f;
        ai.visionDistance = 18f;
        ai.visionAngle = 140f;
        ai.attackDistance = 2f;
        ai.attackCooldown = 1.5f;
        ai.attackDamage = 10;

        Health health = sentinel.AddComponent<Health>();
        health.maxHealth = 60;
        sentinel.AddComponent<DisableOnDeath>();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(sentinel, SentinelPrefabPath);
        Object.DestroyImmediate(sentinel);
        return savedPrefab;
    }

    private static Material GetOrCreateSentinelMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(SentinelMaterialPath);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
        {
            Debug.LogError("Não foi possível encontrar um shader para a Sentinela Rubra.");
            return null;
        }

        material = new Material(shader);
        material.name = "SentinelaRubra";
        material.color = new Color(0.75f, 0.06f, 0.08f);
        AssetDatabase.CreateAsset(material, SentinelMaterialPath);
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

    private static void SetLayerRecursively(Transform root, int layer)
    {
        Undo.RecordObject(root.gameObject, "Configurar layer Enemy");
        root.gameObject.layer = layer;
        PrefabUtility.RecordPrefabInstancePropertyModifications(root.gameObject);
        foreach (Transform child in root)
            SetLayerRecursively(child, layer);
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

    private static Type FindNavMeshSurfaceType()
    {
        foreach (Type surfaceType in TypeCache.GetTypesDerivedFrom<MonoBehaviour>())
        {
            if (surfaceType.FullName == "Unity.AI.Navigation.NavMeshSurface")
                return surfaceType;
        }
        return null;
    }

    private static bool TrySetEnumProperty(Component target, string propertyName, string valueName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (property == null || !property.PropertyType.IsEnum)
            return false;

        object value = Enum.Parse(property.PropertyType, valueName);
        property.SetValue(target, value);
        return true;
    }
}

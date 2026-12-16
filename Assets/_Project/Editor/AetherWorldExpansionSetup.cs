using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class AetherWorldExpansionSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
    private const string NavPath = "Assets/_Project/Data/Main_NavMesh_Expanded.asset";

    [MenuItem("BipRPG/Revisão Conceitual 2.0/Expandir Pátio")]
    public static void Expand()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abra Main em modo de edição.");
        if (GameObject.Find("AetherWorldExpansion") != null)
        {
            Debug.Log("Expansão já presente; configuração existente preservada.");
            return;
        }
        GameObject patio = Require("Zona2_Patio");
        GameObject ground = Require("Chao_Patio");
        GameObject sentinels = Require("Sentinelas_Rubras");
        GameObject boundaries = Require("InvisibleBoundaries");
        NavMeshSurface surface = patio.GetComponent<NavMeshSurface>();
        SentinelAI[] guards = sentinels.GetComponentsInChildren<SentinelAI>(true).OrderBy(x => x.name).ToArray();
        if (surface == null || guards.Length != 6 || AssetDatabase.LoadMainAssetAtPath(NavPath) != null)
            throw new InvalidOperationException("Pátio, seis sentinelas ou caminho da NavMesh não estão nas condições esperadas.");
        Collider groundCollider = ground.GetComponent<Collider>();
        Physics.SyncTransforms();
        if (groundCollider == null || Mathf.Abs(groundCollider.bounds.size.x - 50f) > 0.2f ||
            Mathf.Abs(groundCollider.bounds.size.z - 30f) > 0.2f || Mathf.Abs(groundCollider.bounds.max.y) > 0.2f)
            throw new InvalidOperationException("Dimensões do Pátio diferentes das previstas; inspeção necessária.");
        Transform courtyardBounds = boundaries.transform.Find("CourtyardBoundaries");
        if (courtyardBounds == null) throw new InvalidOperationException("Limites do Pátio não encontrados.");
        Collider[] sideBounds = courtyardBounds.GetComponentsInChildren<Collider>(true)
            .Where(c => Mathf.Abs(Mathf.Abs(c.bounds.center.x) - 25.25f) < 0.4f && c.bounds.size.z > 25f).ToArray();
        if (sideBounds.Length != 2) throw new InvalidOperationException("Não foi possível identificar os dois limites laterais do Pátio.");
        Transform westWall = patio.transform.Find("Muro_Oeste");
        Transform eastWall = patio.transform.Find("Muro_Leste");
        if (westWall == null || eastWall == null) throw new InvalidOperationException("Muros laterais não encontrados.");

        Undo.SetCurrentGroupName("Expandir Pátio Aether");
        int undoGroup = Undo.GetCurrentGroup();
        Undo.RecordObject(westWall.gameObject, "Abrir passagem oeste"); westWall.gameObject.SetActive(false);
        Undo.RecordObject(eastWall.gameObject, "Abrir passagem leste"); eastWall.gameObject.SetActive(false);
        foreach (Collider side in sideBounds) { Undo.RecordObject(side.gameObject, "Abrir limite lateral"); side.gameObject.SetActive(false); }

        GameObject root = Group(patio.transform, "AetherWorldExpansion");
        Material floor = Material("AetherWorldFloor", new Color(0.12f, 0.18f, 0.22f), Color.black);
        Material wall = Material("AetherWorldWall", new Color(0.17f, 0.23f, 0.27f), Color.black);
        Material accent = Material("AetherWorldEnergy", new Color(0.04f, 0.55f, 0.7f), new Color(0.02f, 0.4f, 0.55f));
        Material warning = Material("AetherWorldSeal", new Color(0.55f, 0.08f, 0.08f), new Color(0.25f, 0.01f, 0.01f));

        Box(root.transform, "Parede oeste sul", new Vector3(-24.5f, 1.5f, 38f), new Vector3(1f, 3f, 6f), wall);
        Box(root.transform, "Parede oeste norte", new Vector3(-24.5f, 1.5f, 62f), new Vector3(1f, 3f, 6f), wall);
        Box(root.transform, "Parede leste sul", new Vector3(24.5f, 1.5f, 38f), new Vector3(1f, 3f, 6f), wall);
        Box(root.transform, "Parede leste norte", new Vector3(24.5f, 1.5f, 62f), new Vector3(1f, 3f, 6f), wall);

        Transform workshop = Room(root.transform, "Oficina", -38f, floor, wall, accent);
        Transform guardroom = Room(root.transform, "Guarnição", 38f, floor, wall, accent);
        Transform reactor = Room(root.transform, "Reator", 64f, floor, wall, accent);
        Box(workshop, "Parede externa", new Vector3(-51f, 1.5f, 50f), new Vector3(1f, 3f, 22f), wall);
        Box(guardroom, "Passagem reator sul", new Vector3(51f, 1.5f, 41.5f), new Vector3(1f, 3f, 5f), wall);
        Box(guardroom, "Passagem reator norte", new Vector3(51f, 1.5f, 58.5f), new Vector3(1f, 3f, 5f), wall);
        Box(reactor, "Parede externa", new Vector3(77f, 1.5f, 50f), new Vector3(1f, 3f, 22f), wall);

        ConfigureRoom(workshop, guards, 0, new Vector3(-42f, 0f, 44f), new Vector3(-35f, 0f, 55f));
        ConfigureRoom(guardroom, guards, 2, new Vector3(33f, 0f, 44f), new Vector3(44f, 0f, 55f));
        ConfigureRoom(reactor, guards, 4, new Vector3(59f, 0f, 44f), new Vector3(70f, 0f, 55f));
        BuildPortal(root.transform, floor, wall, accent, warning);

        Bake(surface);
        foreach (SentinelAI guard in guards)
        {
            NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = guard.GetComponent<NavMeshAgent>().agentTypeID, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(guard.transform.position, out NavMeshHit hit, 2f, filter))
                throw new InvalidOperationException("Sentinela sem NavMesh após expansão: " + guard.name);
            Undo.RecordObject(guard.transform, "Ajustar sentinela à navegação");
            guard.transform.position = hit.position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard.transform);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Expansão criada: três áreas, seis sentinelas, escada e portal. Salve a cena após revisar.");
    }

    public static void ExpandAndSaveBatch()
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Expand();
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Falha ao salvar Main.");
            AssetDatabase.SaveAssets();
            Debug.Log("Expansão e cena salvas.");
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static Transform Room(Transform parent, string name, float x, Material floor, Material wall, Material accent)
    {
        Transform room = Group(parent, name).transform;
        Box(room, "Piso", new Vector3(x, -0.5f, 50f), new Vector3(26f, 1f, 22f), floor);
        Box(room, "Parede sul", new Vector3(x, 1.5f, 39f), new Vector3(26f, 3f, 0.7f), wall);
        Box(room, "Parede norte", new Vector3(x, 1.5f, 61f), new Vector3(26f, 3f, 0.7f), wall);
        Box(room, "Cobertura A", new Vector3(x - 6f, 0.8f, 48f), new Vector3(2f, 1.6f, 2f), wall);
        Box(room, "Cobertura B", new Vector3(x + 5f, 0.8f, 52f), new Vector3(2f, 1.6f, 2f), wall);
        Box(room, "Luz de identificação", new Vector3(x, 2.6f, 60.55f), new Vector3(5f, 0.12f, 0.12f), accent);
        return room;
    }

    private static void ConfigureRoom(Transform room, SentinelAI[] guards, int index, Vector3 a, Vector3 b)
    {
        SentinelAlertGroup group = Undo.AddComponent<SentinelAlertGroup>(room.gameObject);
        Transform first = Group(room, "Patrulha A").transform; first.position = a;
        Transform second = Group(room, "Patrulha B").transform; second.position = b;
        for (int i = 0; i < 2; i++)
        {
            SentinelAI guard = guards[index + i];
            Undo.RecordObject(guard, "Configurar encontro");
            Undo.RecordObject(guard.transform, "Posicionar sentinela");
            guard.transform.position = i == 0 ? a : b;
            guard.patrolPoints = new[] { first, second };
            guard.alertGroup = group;
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard.transform);
        }
    }

    private static void BuildPortal(Transform parent, Material floor, Material wall, Material accent, Material warning)
    {
        Transform portalArea = Group(parent, "Acesso ao portal").transform;
        GameObject ramp = Box(portalArea, "Rampa", new Vector3(0f, 1.75f, 53.5f), new Vector3(6f, 0.25f, 10.6f), floor);
        ramp.transform.rotation = Quaternion.Euler(-19.3f, 0f, 0f);
        Box(portalArea, "Plataforma superior", new Vector3(0f, 3.45f, 61f), new Vector3(8f, 0.3f, 7f), floor);
        GameObject gate = Box(portalArea, "Selo da escada", new Vector3(0f, 2.5f, 48.2f), new Vector3(6f, 5f, 0.5f), warning);
        Undo.AddComponent<ForgeAccessBarrier>(gate);
        Box(portalArea, "Proteção lateral esquerda", new Vector3(-3.25f, 2.3f, 53.5f), new Vector3(0.5f, 4.6f, 10.6f), wall);
        Box(portalArea, "Proteção lateral direita", new Vector3(3.25f, 2.3f, 53.5f), new Vector3(0.5f, 4.6f, 10.6f), wall);
        Box(portalArea, "Parede do acesso antigo", new Vector3(0f, 2.5f, 65f), new Vector3(6f, 5f, 0.7f), wall);
        Transform portal = Group(portalArea, "Portal para Forja").transform;
        portal.position = new Vector3(0f, 3.6f, 61f);
        LineRenderer ring = Undo.AddComponent<LineRenderer>(portal.gameObject);
        ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 48; ring.startWidth = ring.endWidth = 0.12f;
        ring.sharedMaterial = accent;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * 1.15f, 1.5f + Mathf.Sin(angle) * 1.5f, 0f));
        }
        Transform destination = Group(portalArea, "Destino Forja").transform;
        destination.position = new Vector3(0f, 0.1f, 71f);
        ForgePortal behaviour = Undo.AddComponent<ForgePortal>(portal.gameObject);
        behaviour.destination = destination;
    }

    private static void Bake(NavMeshSurface surface)
    {
        Undo.RecordObject(surface, "Atualizar navegação do Pátio");
        surface.RemoveData();
        surface.navMeshData = null;
        surface.BuildNavMesh();
        NavMeshData data = surface.navMeshData;
        if (data == null) throw new InvalidOperationException("Não foi possível gerar a NavMesh expandida.");
        surface.RemoveData();
        data.name = "Main_NavMesh_Expanded";
        AssetDatabase.CreateAsset(data, NavPath);
        surface.navMeshData = data;
        surface.AddData();
        EditorUtility.SetDirty(surface);
    }

    private static GameObject Require(string name) => GameObject.Find(name) ?? throw new InvalidOperationException("Objeto ausente: " + name);
    private static GameObject Group(Transform parent, string name)
    {
        GameObject item = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar " + name);
        return item;
    }
    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar " + name);
        item.transform.position = position;
        item.transform.localScale = size;
        item.GetComponent<Renderer>().sharedMaterial = material;
        return item;
    }
    private static Material Material(string name, Color color, Color emission)
    {
        string path = "Assets/_Project/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new InvalidOperationException("Shader URP indisponível.");
        material = new Material(shader) { name = name, color = color };
        if (emission != Color.black) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", emission); }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class EnclosedCampaignSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
    private const string PrefabPath = "Assets/_Project/Prefabs/Characters/SentinelaRubra.prefab";

    [MenuItem("BipRPG/Revisão Conceitual 2.0/Fechar cenário e ampliar provação")]
    public static void Configure()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abra Main em modo de edição.");
        GameObject expansion = GameObject.Find("AetherWorldExpansion");
        if (expansion == null) throw new InvalidOperationException("Expansão do Pátio não encontrada.");
        if (GameObject.Find("EnclosedCampaign") != null)
        {
            Debug.Log("Cenário ampliado já presente; alterações existentes preservadas.");
            return;
        }
        SentinelTrialRoster roster = UnityEngine.Object.FindFirstObjectByType<SentinelTrialRoster>(FindObjectsInactive.Include);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Material wall = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/AetherWorldWall.mat");
        Material steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/AetherIdentitySteel.mat");
        if (roster == null || roster.sentinels == null || roster.sentinels.Length != 6 || player == null || prefab == null || wall == null || steel == null)
            throw new InvalidOperationException("A cena precisa do registro original, Bip, prefab e materiais existentes.");
        if (roster.sentinels.Any(h => h == null || h.GetComponent<SentinelAI>() == null) || roster.sentinels.Distinct().Count() != 6)
            throw new InvalidOperationException("Registro original de sentinelas inválido.");
        SentinelAI prefabAI = prefab.GetComponent<SentinelAI>();
        NavMeshAgent prefabAgent = prefab.GetComponent<NavMeshAgent>();
        if (prefabAI == null || prefabAgent == null || prefab.GetComponent<Health>() == null)
            throw new InvalidOperationException("O prefab precisa de IA, agente e vida.");

        string[] rooms = { "Oficina", "Guarnição", "Reator" };
        Vector3[] candidates = {
            new Vector3(-44f,0f,55f), new Vector3(-35f,0f,44f),
            new Vector3(31f,0f,55f), new Vector3(44f,0f,44f),
            new Vector3(57f,0f,55f), new Vector3(70f,0f,44f)
        };
        Transform[] roomTransforms = new Transform[3];
        SentinelAI[] references = new SentinelAI[3];
        Vector3[] positions = new Vector3[6];
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = prefabAgent.agentTypeID, areaMask = prefabAgent.areaMask };
        for (int roomIndex = 0; roomIndex < rooms.Length; roomIndex++)
        {
            Transform room = expansion.transform.Find(rooms[roomIndex]);
            SentinelAlertGroup alert = room != null ? room.GetComponent<SentinelAlertGroup>() : null;
            SentinelAI reference = roster.sentinels.Select(h => h.GetComponent<SentinelAI>()).FirstOrDefault(ai => ai.alertGroup == alert);
            if (room == null || alert == null || reference == null || reference.patrolPoints == null || reference.patrolPoints.Length == 0)
                throw new InvalidOperationException("Grupo de patrulha ausente em " + rooms[roomIndex]);
            roomTransforms[roomIndex] = room;
            references[roomIndex] = reference;
            foreach (Transform waypoint in reference.patrolPoints)
                if (waypoint == null || !NavMesh.SamplePosition(waypoint.position, out _, 2f, filter))
                    throw new InvalidOperationException("Waypoint sem navegação em " + rooms[roomIndex]);
            for (int local = 0; local < 2; local++)
            {
                int index = roomIndex * 2 + local;
                if (!NavMesh.SamplePosition(candidates[index], out NavMeshHit hit, 1.5f, filter))
                    throw new InvalidOperationException("Posição sem NavMesh em " + rooms[roomIndex]);
                NavMeshPath path = new NavMeshPath();
                if (!NavMesh.CalculatePath(hit.position, reference.patrolPoints[0].position, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("Rota incompleta em " + rooms[roomIndex]);
                positions[index] = hit.position;
            }
        }

        Undo.SetCurrentGroupName("Fechar cenário e ampliar provação");
        int undoGroup = Undo.GetCurrentGroup();
        Transform root = Group(null, "EnclosedCampaign");
        NavMeshModifier modifier = Undo.AddComponent<NavMeshModifier>(root.gameObject);
        modifier.ignoreFromBuild = true;
        modifier.applyToChildren = true;
        BuildEnclosure(root, wall, steel);
        List<Health> required = new List<Health>(roster.sentinels);
        for (int roomIndex = 0; roomIndex < rooms.Length; roomIndex++)
        {
            Transform reinforcement = Group(root, "Reforços - " + rooms[roomIndex]);
            for (int local = 0; local < 2; local++)
            {
                GameObject guard = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Undo.RegisterCreatedObjectUndo(guard, "Adicionar sentinela");
                Undo.SetTransformParent(guard.transform, reinforcement, "Agrupar sentinela");
                guard.name = "Sentinela adicional " + (roomIndex * 2 + local + 1).ToString("00");
                guard.transform.position = positions[roomIndex * 2 + local];
                SentinelAI ai = guard.GetComponent<SentinelAI>();
                Undo.RecordObject(ai, "Configurar patrulha e grupo");
                ai.player = player.transform;
                ai.alertGroup = roomTransforms[roomIndex].GetComponent<SentinelAlertGroup>();
                ai.patrolPoints = references[roomIndex].patrolPoints.ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
                PrefabUtility.RecordPrefabInstancePropertyModifications(guard.transform);
                required.Add(guard.GetComponent<Health>());
            }
        }
        Undo.RecordObject(roster, "Atualizar provação");
        roster.sentinels = required.ToArray();
        EditorUtility.SetDirty(roster);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Cenário fechado e 12 sentinelas registradas; rotas iniciais completas.");
    }

    private static void BuildEnclosure(Transform root, Material wall, Material roof)
    {
        Transform village = Group(root, "Vila e corredor");
        Box(village,"Vila oeste",new Vector3(-20.25f,5f,0f),new Vector3(.5f,10f,40f),wall);
        Box(village,"Vila leste",new Vector3(20.25f,5f,0f),new Vector3(.5f,10f,40f),wall);
        Box(village,"Vila sul",new Vector3(0f,5f,-20.25f),new Vector3(40f,10f,.5f),wall);
        foreach (int side in new[] { -1, 1 })
            Box(village,"Vila norte",new Vector3(side * 11.5f,5f,20.25f),new Vector3(17f,10f,.5f),wall);
        Box(village,"Cobertura da vila",new Vector3(0f,10f,0f),new Vector3(40f,.3f,40f),roof);
        foreach (int side in new[] { -1, 1 })
            Box(village,"Parede do corredor",new Vector3(side * 3.35f,4f,27.5f),new Vector3(.5f,8f,15f),wall);
        Box(village,"Cobertura do corredor",new Vector3(0f,8f,27.5f),new Vector3(6.2f,.3f,15f),roof);

        Transform courtyard = Group(root, "Pátio e salas");
        Box(courtyard,"Cobertura do pátio",new Vector3(0f,10f,50f),new Vector3(50f,.3f,30f),roof);
        foreach (int side in new[] { -1, 1 })
        foreach (float z in new[] { 35.5f, 64.5f })
            Box(courtyard,"Muro alto do pátio",new Vector3(side * 14f,6.5f,z),new Vector3(22f,7f,1f),wall);
        foreach (float x in new[] { -38f, 38f, 64f })
        {
            Box(courtyard,"Cobertura da sala",new Vector3(x,8f,50f),new Vector3(26f,.3f,22f),roof);
            foreach (float z in new[] { 39f, 61f })
                Box(courtyard,"Parede alta da sala",new Vector3(x,5.5f,z),new Vector3(26f,5f,.7f),wall);
        }
        foreach (float x in new[] { -51f, 77f })
            Box(courtyard,"Parede alta externa",new Vector3(x,5.5f,50f),new Vector3(1f,5f,22f),wall);

        Transform forge = Group(root, "Forja");
        const float radius = 15.2f;
        float width = 2f * radius * Mathf.Tan(Mathf.PI / 16f) + .1f;
        for (int i = 0; i < 16; i++)
        {
            float angle = i * 22.5f;
            Vector3 radial = Quaternion.Euler(0f,angle,0f) * Vector3.forward;
            Box(forge,"Parede da forja",new Vector3(0f,9f,82f) + radial * radius,new Vector3(width,18f,.35f),wall,angle);
        }
        Box(forge,"Cobertura da forja",new Vector3(0f,18f,82f),new Vector3(31f,.3f,31f),roof);
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject item = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        if (parent != null) Undo.SetTransformParent(item.transform, parent, "Agrupar cenário");
        return item.transform;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, float yaw = 0f)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar cenário");
        item.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        item.transform.localScale = size;
        item.GetComponent<Renderer>().sharedMaterial = material;
    }

    public static void ConfigureAndSaveBatch()
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Configure();
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Falha ao salvar Main.");
            Debug.Log("Cenário e provação salvos em Main.");
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}

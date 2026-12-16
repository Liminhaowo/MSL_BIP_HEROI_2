using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class Revision22Diagnostics
{
    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Abrir diálogo temporariamente")]
    private static void OpenDialogueTemporarily()
    {
        if (!EditorApplication.isPlaying || DialogueUI.Busy) return;
        Interactable lumen = UnityEngine.Object.FindAnyObjectByType<Interactable>();
        if (DialogueUI.Instance != null && lumen != null && lumen.dialogue != null)
            DialogueUI.Instance.Open(lumen.dialogue, lumen.transform);
    }
    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Habilitar magia temporariamente")]
    private static void UnlockMagicTemporarily()
    {
        if (EditorApplication.isPlaying)
            QuestFlags.HasLightPulse = true;
    }

    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Posicionar junto ao Lumen")]
    private static void PlaceNearLumen()
    {
        GameObject lumen = GameObject.Find("Arcano_Lumen");
        if (lumen != null)
            PlacePlayer(lumen.transform.position + Vector3.back * 1.5f);
    }

    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Posicionar no Pátio")]
    private static void PlaceInPatio()
    {
        SentinelAI sentinel = UnityEngine.Object.FindAnyObjectByType<SentinelAI>();
        if (sentinel != null)
            PlaceOnHumanoidMesh(sentinel.transform.position + sentinel.transform.forward * 6f);
    }

    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Posicionar na Forja")]
    private static void PlaceInForge()
    {
        BossController boss = UnityEngine.Object.FindAnyObjectByType<BossController>();
        if (boss != null)
            PlaceOnHumanoidMesh(boss.transform.position + Vector3.back * 8f);
    }

    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Registrar estado das sentinelas")]
    private static void ReportSentinels()
    {
        foreach (SentinelAI sentinel in UnityEngine.Object.FindObjectsByType<SentinelAI>(FindObjectsSortMode.None))
        {
            NavMeshAgent agent = sentinel.Agent;
            if (agent == null || !agent.isOnNavMesh)
            {
                Debug.Log($"[IA 2.2] {sentinel.name}: fora da NavMesh.");
                continue;
            }
            Debug.Log($"[IA 2.2] {sentinel.name}: estado={sentinel.CurrentState}; destino={agent.destination}; " +
                $"pendente={agent.pathPending}; rota={agent.pathStatus}; velocidadeDesejada={agent.desiredVelocity}; " +
                $"distância={agent.remainingDistance:F2}; rotaçãoAgente={agent.updateRotation}; " +
                $"pedidos={sentinel.DestinationRequests}; tempo={Time.timeSinceLevelLoad:F1}s.");
        }
    }

    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Posicionar junto ao Lumen", true)]
    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Habilitar magia temporariamente", true)]
    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Posicionar no Pátio", true)]
    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Posicionar na Forja", true)]
    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Registrar estado das sentinelas", true)]
    [MenuItem("BipRPG/Revisão 2.2/Diagnóstico manual/Abrir diálogo temporariamente", true)]
    private static bool IsPlaying() => EditorApplication.isPlaying;

    private static void PlaceOnHumanoidMesh(Vector3 desired)
    {
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 3f, filter))
            PlacePlayer(hit.position + Vector3.up * 0.1f);
        else
            Debug.LogWarning("Não foi encontrado um local navegável para Bip.");
    }

    private static void PlacePlayer(Vector3 position)
    {
        if (!EditorApplication.isPlaying)
            return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        CharacterController controller = player != null ? player.GetComponent<CharacterController>() : null;
        if (controller == null)
            return;
        foreach (Interactable interaction in UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            if (interaction.isActiveAndEnabled)
            {
                interaction.enabled = false;
                interaction.enabled = true;
            }
        controller.enabled = false;
        player.transform.position = position;
        controller.enabled = true;
        Physics.SyncTransforms();
    }

    [MenuItem("BipRPG/Revisão 2.2/Medir contato com o chão")]
    public static void ReportGrounding()
    {
        Physics.SyncTransforms();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        BossController boss = UnityEngine.Object.FindAnyObjectByType<BossController>();
        if (player != null)
            ReportCharacter(player);
        if (boss != null)
            ReportCharacter(boss.gameObject);
    }

    public static void ReportMainInBatch()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity");
        ReportGrounding();
    }

    private static void ReportCharacter(GameObject actor)
    {
        Transform model = actor.transform.Find("Model");
        Collider body = actor.GetComponent<Collider>();
        CharacterController controller = actor.GetComponent<CharacterController>();
        NavMeshAgent agent = actor.GetComponent<NavMeshAgent>();
        float height = body != null ? body.bounds.size.y : 2f;
        Vector3 origin = actor.transform.position + Vector3.up * (height + 2f);
        RaycastHit[] groundHits = Physics.RaycastAll(origin, Vector3.down, height + 12f, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(groundHits, (a, b) => a.distance.CompareTo(b.distance));
        string floor = "não encontrado";
        foreach (RaycastHit hit in groundHits)
        {
            if (hit.transform == actor.transform || hit.transform.IsChildOf(actor.transform) ||
                hit.collider.GetComponentInParent<Health>() != null)
                continue;
            floor = $"{hit.collider.name} Y={hit.point.y:F4}";
            break;
        }

        Debug.Log($"[Medição 2.2] {actor.name}: Play={EditorApplication.isPlaying}; raiz={actor.transform.position}; " +
                  $"modeloLocal={(model != null ? model.localPosition.ToString("F4") : "ausente")}; piso={floor}; " +
                  $"baseCollider={(body != null ? body.bounds.min.y.ToString("F4") : "ausente")}; " +
                  $"isGrounded={(controller != null ? controller.isGrounded.ToString() : "n/a")}; " +
                  $"skin={(controller != null ? controller.skinWidth.ToString("F4") : "n/a")}");
        if (agent != null)
        {
            string next = agent.isOnNavMesh ? agent.nextPosition.ToString("F4") : "fora da NavMesh";
            NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            string sampled = NavMesh.SamplePosition(actor.transform.position, out NavMeshHit nav, 3f, filter)
                ? nav.position.ToString("F4") : "não encontrada";
            Debug.Log($"[Medição 2.2] {actor.name}: agente tipo={agent.agentTypeID}; ativo={agent.isOnNavMesh}; " +
                      $"nextPosition={next}; superfície={sampled}; baseOffset={agent.baseOffset:F4}");
        }

        if (model == null)
            return;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Debug.Log($"[Medição 2.2] {actor.name}: Renderer={renderer.name}; boundsY=[{renderer.bounds.min.y:F4},{renderer.bounds.max.y:F4}]");
            if (!(renderer is SkinnedMeshRenderer skinned))
                continue;
            Mesh baked = new Mesh();
            try
            {
                skinned.BakeMesh(baked);
                float lowest = float.PositiveInfinity;
                float highest = float.NegativeInfinity;
                Vector3 lowestPoint = Vector3.zero;
                foreach (Vector3 vertex in baked.vertices)
                {
                    Vector3 world = skinned.transform.TransformPoint(vertex);
                    if (world.y < lowest)
                    {
                        lowest = world.y;
                        lowestPoint = world;
                    }
                    highest = Mathf.Max(highest, world.y);
                }
                if (!float.IsPositiveInfinity(lowest))
                    Debug.Log($"[Medição 2.2] {actor.name}: vértice visível inferior={lowestPoint.ToString("F4")}; " +
                              $"máximoY={highest:F4}; altura visível={highest - lowest:F4}; vértices={baked.vertexCount}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baked);
            }
        }
        foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
        {
            string lower = part.name.ToLowerInvariant();
            if (lower.Contains("foot") || lower.Contains("toe"))
                Debug.Log($"[Medição 2.2] {actor.name}: osso={part.name}; posição={part.position.ToString("F4")}");
        }
    }
}

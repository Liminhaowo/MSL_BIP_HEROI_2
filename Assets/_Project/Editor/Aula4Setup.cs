using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class Aula4Setup
{
    private const string PrefabsFolder = "Assets/_Project/Prefabs";
    private const string CharactersFolder = "Assets/_Project/Art/Characters";
    private const string MaterialsFolder = "Assets/_Project/Materials";
    private const string SpikePrefabPath = PrefabsFolder + "/SpikeMarker.prefab";
    private const string SentinelPrefabPath = PrefabsFolder + "/SentinelaRubra.prefab";
    private const string CorePrefabPath = PrefabsFolder + "/Nucleo.prefab";
    private const string SpikeMaterialPath = MaterialsFolder + "/SpikeWarning.mat";
    private const string CoreMaterialPath = MaterialsFolder + "/Nucleo.mat";
    private const string BossAnimatorPath = CharactersFolder + "/Boss.controller";
    private const string SummonGroupName = "BossSummonPoints";

    private static readonly string[] TriggerNames =
    {
        "Awaken", "Strike", "Charge", "Stunned", "Roar", "Slam", "Summon", "Death"
    };

    [MenuItem("BipRPG/Aula 4/Montar Boss")]
    public static void MontarBoss()
    {
        GameObject bossObject = Selection.activeGameObject;
        if (bossObject == null)
        {
            Debug.LogError("Selecione o modelo do Imperador Rubro antes de montar o boss.");
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("Não encontrei um objeto com a tag Player. Configure o Bip antes de montar o boss.");
            return;
        }

        Health health = bossObject.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(bossObject);
        Undo.RecordObject(health, "Configurar vida do Boss");
        health.maxHealth = 1500;
        health.damageMultiplier = 1f;

        NavMeshAgent agent = bossObject.GetComponent<NavMeshAgent>();
        if (agent == null)
            agent = Undo.AddComponent<NavMeshAgent>(bossObject);
        Undo.RecordObject(agent, "Configurar NavMeshAgent do Boss");
        agent.speed = 3.5f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 3.5f;
        agent.radius = 0.7f;
        agent.height = Mathf.Max(2f, CalcularAltura(bossObject));

        CapsuleCollider capsule = bossObject.GetComponent<CapsuleCollider>();
        if (capsule == null)
            capsule = Undo.AddComponent<CapsuleCollider>(bossObject);
        Bounds bounds = CalcularBounds(bossObject);
        Undo.RecordObject(capsule, "Ajustar collider do Boss");
        capsule.direction = 1;
        capsule.height = Mathf.Max(2f, bounds.size.y);
        capsule.radius = Mathf.Max(0.5f, Mathf.Min(bounds.size.x, bounds.size.z) * 0.35f);
        capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);

        Animator animator = bossObject.GetComponentInChildren<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(bossObject);

        if (animator.runtimeAnimatorController == null)
        {
            Undo.RecordObject(animator, "Ligar Animator do Imperador");
            animator.runtimeAnimatorController = CreateBossAnimator(bossObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }

        GameObject spikePrefab = CreateSpikePrefab();
        GameObject corePrefab = CreateCorePrefab();
        GameObject sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            PrefabsFolder + "/Characters/SentinelaRubra.prefab");
        if (sentinelPrefab == null)
            sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        if (sentinelPrefab == null)
            Debug.LogWarning("SentinelaRubra.prefab não encontrado. Rode BipRPG > Aula 3 > Criar Patrulha de Sentinelas primeiro.");

        Transform[] summonPoints = CreateSummonPoints(bossObject.transform.position);

        BossController controller = bossObject.GetComponent<BossController>();
        if (controller == null)
            controller = Undo.AddComponent<BossController>(bossObject);
        Undo.RecordObject(controller, "Ligar componentes do Imperador");
        controller.animator = animator;
        controller.health = health;
        controller.agent = agent;
        controller.player = playerObject.transform;
        controller.spikeMarkerPrefab = spikePrefab;
        controller.sentinelPrefab = sentinelPrefab;
        controller.corePrefab = corePrefab;
        controller.summonPoints = summonPoints;
        controller.wakeUp = false;

        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
        EditorUtility.SetDirty(bossObject);
        EditorSceneManager.MarkSceneDirty(bossObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Imperador Rubro montado. Confira o Bake da NavMesh da arena. Use F1 para acordá-lo no Play.");
    }

    private static AnimatorController CreateBossAnimator(GameObject boss)
    {
        EnsureFolder(CharactersFolder);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossAnimatorPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(BossAnimatorPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        }

        foreach (string trigger in TriggerNames)
        {
            if (!HasParameter(controller, trigger, AnimatorControllerParameterType.Trigger))
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        }
        if (!HasParameter(controller, "Speed", AnimatorControllerParameterType.Float))
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine root = controller.layers[0].stateMachine;
        AnimatorState idleState = FindState(root, "Idle");
        if (idleState == null)
            idleState = root.AddState("Idle");

        AnimationClip idleClip = FindClip(boss, "idle", "wait", "parado");
        if (idleClip == null)
            Debug.LogWarning("Clipe Idle do Imperador Rubro não encontrado; o estado Idle ficará sem motion.");
        idleState.motion = idleClip;
        root.defaultState = idleState;

        string[][] clipTerms =
        {
            new[] { "awaken", "wake", "despertar" },
            new[] { "strike", "bash", "shield", "escudo", "golpe" },
            new[] { "charge", "investida" },
            new[] { "stunned", "stun", "atordoado" },
            new[] { "roar", "rugido" },
            new[] { "slam", "spike", "espinho" },
            new[] { "summon", "invocar" },
            new[] { "death", "die", "morte" }
        };

        for (int i = 0; i < TriggerNames.Length; i++)
        {
            string triggerName = TriggerNames[i];
            AnimatorState state = FindState(root, triggerName);
            if (state == null)
                state = root.AddState(triggerName);

            AnimationClip clip = FindClip(boss, clipTerms[i]);
            if (clip == null)
                Debug.LogWarning($"Clipe {triggerName} do Imperador Rubro não encontrado; o estado ficará sem motion.");
            state.motion = clip;

            if (!HasAnyStateTransition(root, state))
            {
                AnimatorStateTransition enter = root.AddAnyStateTransition(state);
                enter.hasExitTime = false;
                enter.duration = 0.08f;
                enter.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
            }

            if (triggerName != "Death" && state.transitions.Length == 0)
            {
                AnimatorStateTransition exit = state.AddTransition(idleState);
                exit.hasExitTime = true;
                exit.exitTime = 0.9f;
                exit.duration = 0.1f;
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static GameObject CreateSpikePrefab()
    {
        EnsureFolder(PrefabsFolder);
        EnsureFolder(MaterialsFolder);
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(SpikePrefabPath);
        if (existing != null)
            return existing;

        Material material = GetOrCreateMaterial(SpikeMaterialPath, new Color(0.85f, 0.035f, 0.055f), new Color(0.35f, 0.01f, 0.02f));
        if (material == null)
            return null;

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "SpikeMarker";
        marker.transform.localScale = new Vector3(2f, 0.08f, 2f);
        marker.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(marker.GetComponent<Collider>());

        GameObject spikes = new GameObject("Spikes");
        spikes.transform.SetParent(marker.transform, false);
        spikes.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        Vector3[] offsets =
        {
            new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.4f, 0f, -0.4f),
            new Vector3(-0.4f, 0f, 0.4f), new Vector3(0.4f, 0f, 0.4f)
        };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spike.name = $"Spike_{i + 1}";
            spike.transform.SetParent(spikes.transform, false);
            spike.transform.localPosition = offsets[i] + Vector3.up * 0.35f;
            spike.transform.localScale = new Vector3(0.12f, 0.38f, 0.12f);
            spike.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(spike.GetComponent<Collider>());
        }
        spikes.SetActive(false);

        SpikeMarker script = marker.AddComponent<SpikeMarker>();
        script.spikesVisual = spikes;
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(marker, SpikePrefabPath);
        Object.DestroyImmediate(marker);
        return savedPrefab;
    }

    private static GameObject CreateCorePrefab()
    {
        EnsureFolder(PrefabsFolder);
        EnsureFolder(MaterialsFolder);
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefabPath);
        if (existing != null)
            return existing;

        Material material = GetOrCreateMaterial(CoreMaterialPath, Color.cyan, Color.cyan * 2f);
        if (material == null)
            return null;

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Nucleo";
        core.transform.localScale = Vector3.one * 0.65f;
        core.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(core.GetComponent<Collider>());
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(core, CorePrefabPath);
        Object.DestroyImmediate(core);
        return savedPrefab;
    }

    private static Material GetOrCreateMaterial(string path, Color color, Color emission)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
        {
            Debug.LogError("Não foi possível encontrar um shader URP/Lit ou Standard.");
            return null;
        }

        material = new Material(shader);
        material.name = System.IO.Path.GetFileNameWithoutExtension(path);
        material.color = color;
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Transform[] CreateSummonPoints(Vector3 bossPosition)
    {
        GameObject groupObject = GameObject.Find(SummonGroupName);
        if (groupObject == null)
        {
            groupObject = new GameObject(SummonGroupName);
            Undo.RegisterCreatedObjectUndo(groupObject, "Criar pontos de invocação");
        }

        Vector3[] positions =
        {
            bossPosition + new Vector3(-3.5f, 0f, -2f),
            bossPosition + new Vector3(3.5f, 0f, -2f)
        };
        Transform[] points = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            string pointName = $"SummonPoint_{i + 1}";
            Transform point = groupObject.transform.Find(pointName);
            if (point == null)
            {
                GameObject pointObject = new GameObject(pointName);
                Undo.RegisterCreatedObjectUndo(pointObject, "Criar " + pointName);
                pointObject.transform.SetParent(groupObject.transform, false);
                point = pointObject.transform;
            }
            point.position = positions[i];
            points[i] = point;
        }
        return points;
    }

    private static bool HasParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter parameter in controller.parameters)
        {
            if (parameter.name == name && parameter.type == type)
                return true;
        }
        return false;
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string stateName)
    {
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == stateName)
                return child.state;
        }
        return null;
    }

    private static bool HasAnyStateTransition(AnimatorStateMachine machine, AnimatorState state)
    {
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
        {
            if (transition.destinationState == state)
                return true;
        }
        return false;
    }

    private static AnimationClip FindClip(GameObject character, params string[] terms)
    {
        string[] modelGuids = AssetDatabase.FindAssets("t:Model");
        foreach (string guid in modelGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().Contains(character.name.ToLowerInvariant()))
                continue;

            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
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

    private static Bounds CalcularBounds(GameObject objeto)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(objeto.transform.position, Vector3.one * 2f);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static float CalcularAltura(GameObject objeto)
    {
        return CalcularBounds(objeto).size.y;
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
}

using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Aula1Setup
{
    [MenuItem("BipRPG/Aula 1/Montar Greybox")]
    public static void MontarGreybox()
    {
        if (GameObject.Find("Zona1_Vila") != null || GameObject.Find("Zona2_Patio") != null ||
            GameObject.Find("Zona3_Forja") != null)
        {
            Debug.LogWarning("O greybox já existe na cena. Use os menus de ajuste para preservar a montagem.");
            return;
        }

        GameObject vila = CriarGrupo("Zona1_Vila");
        CriarCubo(vila, "Chao_Vila", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f));
        GameObject praca = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        praca.name = "Praca_Central";
        praca.transform.SetParent(vila.transform);
        praca.transform.position = new Vector3(0f, 0.02f, 0f);
        praca.transform.localScale = new Vector3(8f, 0.1f, 8f);
        Undo.RegisterCreatedObjectUndo(praca, "Criar Praca");

        GameObject corredor = CriarGrupo("Corredor");
        CriarCubo(corredor, "Chao_Corredor", new Vector3(0f, -0.5f, 30f), new Vector3(6f, 1f, 20f));

        GameObject patio = CriarGrupo("Zona2_Patio");
        CriarCubo(patio, "Chao_Patio", new Vector3(0f, -0.5f, 50f), new Vector3(50f, 1f, 30f));
        CriarCubo(patio, "Muro_Norte", new Vector3(-14f, 1.5f, 64.5f), new Vector3(22f, 3f, 1f));
        CriarCubo(patio, "Muro_Norte_Direita", new Vector3(14f, 1.5f, 64.5f), new Vector3(22f, 3f, 1f));
        CriarCubo(patio, "Muro_Sul", new Vector3(-14f, 1.5f, 35.5f), new Vector3(22f, 3f, 1f));
        CriarCubo(patio, "Muro_Sul_Direita", new Vector3(14f, 1.5f, 35.5f), new Vector3(22f, 3f, 1f));
        CriarCubo(patio, "Muro_Oeste", new Vector3(-24.5f, 1.5f, 50f), new Vector3(1f, 3f, 30f));
        CriarCubo(patio, "Muro_Leste", new Vector3(24.5f, 1.5f, 50f), new Vector3(1f, 3f, 30f));

        Vector2[] caixas =
        {
            new Vector2(-16f, 42f), new Vector2(-8f, 42f), new Vector2(8f, 42f),
            new Vector2(16f, 42f), new Vector2(-18f, 50f), new Vector2(-10f, 52f),
            new Vector2(10f, 48f), new Vector2(18f, 52f), new Vector2(-6f, 58f),
            new Vector2(6f, 58f)
        };
        for (int i = 0; i < caixas.Length; i++)
            CriarCubo(patio, $"Caixa_{i + 1:00}", new Vector3(caixas[i].x, 0.75f, caixas[i].y), new Vector3(1.5f, 1.5f, 1.5f));

        CriarCubo(corredor, "Portao", new Vector3(0f, 3.5f, 65f), new Vector3(6f, 1f, 1f));
        CriarCubo(corredor, "Ponte_Forja", new Vector3(0f, -0.5f, 66f), new Vector3(6f, 1f, 4f));

        GameObject forja = CriarGrupo("Zona3_Forja");
        GameObject arena = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        arena.name = "Arena_Forja";
        arena.transform.SetParent(forja.transform);
        arena.transform.position = new Vector3(0f, -0.5f, 82f);
        arena.transform.localScale = new Vector3(30f, 0.5f, 30f);
        Undo.RegisterCreatedObjectUndo(arena, "Criar Arena");

        Vector3[] pilares =
        {
            new Vector3(-8f, 2.5f, 74f), new Vector3(8f, 2.5f, 74f),
            new Vector3(-8f, 2.5f, 90f), new Vector3(8f, 2.5f, 90f)
        };
        for (int i = 0; i < pilares.Length; i++)
            CriarCubo(forja, $"Pilar_{i + 1}", pilares[i], new Vector3(2f, 5f, 2f));

        Light[] lights = Object.FindObjectsByType<Light>();
        foreach (Light light in lights)
        {
            if (light.type == LightType.Directional)
            {
                Undo.RecordObject(light, "Ajustar luz azul");
                light.color = new Color(0.65f, 0.82f, 1f);
            }
        }

        GameObject luzForja = new GameObject("Point_Luz_Vermelha");
        luzForja.transform.SetParent(forja.transform);
        luzForja.transform.position = new Vector3(0f, 7f, 82f);
        Light point = luzForja.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = Color.red;
        point.range = 25f;
        point.intensity = 2.5f;
        Undo.RegisterCreatedObjectUndo(luzForja, "Criar luz vermelha");

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Greybox da Aula 1 criada.");
    }

    [MenuItem("BipRPG/Aula 1/Configurar Bip")]
    public static void ConfigurarBip()
    {
        GameObject bip = Selection.activeGameObject;
        if (bip == null)
        {
            Debug.LogWarning("Selecione o modelo do Bip antes de configurar.");
            return;
        }

        Undo.RecordObject(bip, "Configurar Bip");
        bip.tag = "Player";
        AdicionarOuCriarLayer("Player");
        bip.layer = LayerMask.NameToLayer("Player");

        CharacterController controller = bip.GetComponent<CharacterController>();
        if (controller == null)
            controller = Undo.AddComponent<CharacterController>(bip);

        Bounds bounds = CalcularBounds(bip);
        controller.height = Mathf.Max(1f, bounds.size.y);
        controller.radius = Mathf.Max(0.2f, Mathf.Min(bounds.size.x, bounds.size.z) * 0.25f);
        controller.center = new Vector3(0f, controller.height * 0.5f, 0f);

        if (bip.GetComponent<PlayerMovement>() == null)
            Undo.AddComponent<PlayerMovement>(bip);

        EditorUtility.SetDirty(bip);
        EditorSceneManager.MarkSceneDirty(bip.scene);
        Debug.Log("Bip configurado como Player.");
    }

    [MenuItem("BipRPG/Aula 1/Criar Animator do Bip")]
    public static void CriarAnimatorDoBip()
    {
        GameObject bip = Selection.activeGameObject;
        if (bip == null)
        {
            Debug.LogWarning("Selecione o modelo do Bip antes de criar o Animator.");
            return;
        }

        const string folder = "Assets/_Project/Art/Characters";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art"))
                AssetDatabase.CreateFolder("Assets/_Project", "Art");
            AssetDatabase.CreateFolder("Assets/_Project/Art", "Characters");
        }

        Animator animator = bip.GetComponentInChildren<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(bip);
        Undo.RecordObject(animator, "Ligar Animator do Bip");
        PlayerMovement movement = bip.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            Undo.RecordObject(movement, "Ligar animação ao movimento");
            movement.animator = animator;
            PrefabUtility.RecordPrefabInstancePropertyModifications(movement);
        }
        EditorSceneManager.MarkSceneDirty(bip.scene);
        if (animator.runtimeAnimatorController != null)
            return;

        string controllerPath = folder + "/Bip.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        }

        animator.runtimeAnimatorController = controller;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

        AnimatorStateMachine root = controller.layers[0].stateMachine;
        if (root.states.Length > 0)
            return;

        AnimationClip idleClip = ProcurarClip(bip, "idle");
        AnimationClip walkClip = ProcurarClip(bip, "walk");
        AnimationClip runClip = ProcurarClip(bip, "run");

        if (idleClip == null) Debug.LogWarning("Clipe Idle não encontrado no FBX do Bip.");
        if (walkClip == null) Debug.LogWarning("Clipe Andar não encontrado no FBX do Bip.");
        if (runClip == null) Debug.LogWarning("Clipe Correr não encontrado no FBX do Bip.");

        controller.CreateBlendTreeInController("Movimento", out BlendTree tree, 0);
        tree.blendParameter = "Speed";
        tree.blendType = BlendTreeType.Simple1D;
        if (idleClip != null)
            tree.AddChild(idleClip, 0f);
        if (walkClip != null)
            tree.AddChild(walkClip, 0.5f);
        if (runClip != null)
            tree.AddChild(runClip, 1f);

        foreach (ChildAnimatorState child in root.states)
        {
            if (child.state.name == "Movimento")
            {
                child.state.motion = tree;
                root.defaultState = child.state;
                break;
            }
        }

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(bip);
        AssetDatabase.SaveAssets();
        Debug.Log("Animator do Bip criado.");
    }

    private static GameObject CriarGrupo(string nome)
    {
        GameObject grupo = new GameObject(nome);
        Undo.RegisterCreatedObjectUndo(grupo, $"Criar {nome}");
        return grupo;
    }

    private static GameObject CriarCubo(GameObject pai, string nome, Vector3 posicao, Vector3 escala)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nome;
        cubo.transform.SetParent(pai.transform);
        cubo.transform.position = posicao;
        cubo.transform.localScale = escala;
        Undo.RegisterCreatedObjectUndo(cubo, $"Criar {nome}");
        return cubo;
    }

    private static void AdicionarOuCriarLayer(string nome)
    {
        for (int i = 0; i < 32; i++)
        {
            if (LayerMask.LayerToName(i) == nome)
                return;
        }

        SerializedObject manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = manager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = nome;
                manager.ApplyModifiedProperties();
                return;
            }
        }
        Debug.LogWarning("Não há slot vazio para criar a layer Player.");
    }

    private static Bounds CalcularBounds(GameObject objeto)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(objeto.transform.position, Vector3.one);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static AnimationClip ProcurarClip(GameObject bip, string termo)
    {
        string[] guids = AssetDatabase.FindAssets("t:Model " + termo);
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().Contains(bip.name.ToLowerInvariant()))
                continue;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip)
                {
                    string name = clip.name.ToLowerInvariant();
                    if (name.Contains(termo) || name.Contains("idle") && termo == "idle")
                        return clip;
                }
            }
        }
        return null;
    }
}

using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AetherWorldArchitectureSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Main.unity";

    [MenuItem("BipRPG/Revisão Conceitual 2.0/Arquitetura modular")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abra Main em modo de edição.");

        GameObject identity = GameObject.Find("AetherWorldIdentity");
        if (identity == null || GameObject.Find("AetherWorldExpansion") == null || GameObject.Find("Zona3_Forja") == null)
            throw new InvalidOperationException("A expansão e a identidade visual existentes são necessárias.");
        if (identity.transform.Find("AetherWorldArchitecture") != null)
        {
            Debug.Log("Arquitetura modular já presente; configuração existente preservada.");
            return;
        }

        Material steel = RequireMaterial("AetherIdentitySteel");
        Material cyan = RequireMaterial("AetherIdentityCyan");
        Material ruby = RequireMaterial("AetherIdentityRuby");
        Material gold = RequireMaterial("AetherIdentityGold");
        Undo.SetCurrentGroupName("Adicionar arquitetura modular Aether");
        int undoGroup = Undo.GetCurrentGroup();
        Transform root = Group(identity.transform, "AetherWorldArchitecture");

        BuildVillage(root, steel, cyan);
        BuildRoom(root, "Oficina", -38f, steel, cyan);
        BuildRoom(root, "Guarnição", 38f, steel, ruby);
        BuildRoom(root, "Reator", 64f, steel, gold);
        BuildForge(root, steel, ruby, gold);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Arquitetura modular criada com teto parcial, painéis regionais e anel da Forja; revisão visual pendente.");
    }

    public static void BuildAndSaveBatch()
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Build();
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Não foi possível salvar Main.");
            AssetDatabase.SaveAssets();
            Debug.Log("Arquitetura modular salva em Main.");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void BuildVillage(Transform root, Material steel, Material cyan)
    {
        Transform village = Group(root, "Vila Engrenagem - oficinas");
        foreach (float x in new[] { -21f, 21f })
        {
            Box(village, "Módulo de oficina", new Vector3(x, 1.6f, -5f), new Vector3(1.2f, 3.2f, 2.6f), steel);
            Box(village, "Painel de energia", new Vector3(x, 1.8f, -6.36f), new Vector3(0.78f, 1.8f, 0.06f), cyan);
            Box(village, "Viga superior", new Vector3(x, 3.35f, -5f), new Vector3(1.8f, 0.16f, 3.1f), steel);
            for (int i = 0; i < 3; i++)
                Box(village, "Aleta de ventilação", new Vector3(x, 1.25f + i * 0.38f, -6.42f), new Vector3(0.52f, 0.045f, 0.035f), cyan);
        }

        Box(village, "Travessa do acesso central", new Vector3(0f, 4.5f, 16f), new Vector3(30f, 0.28f, 0.45f), steel);
        Box(village, "Sinal luminoso da passagem", new Vector3(0f, 4.31f, 15.72f), new Vector3(12f, 0.055f, 0.08f), cyan);
    }

    private static void BuildRoom(Transform root, string name, float centerX, Material steel, Material accent)
    {
        Transform room = Group(root, name + " - estrutura");
        for (int i = 0; i < 3; i++)
        {
            float z = 43f + i * 7f;
            Box(room, "Viga transversal", new Vector3(centerX, 4.7f, z), new Vector3(23.5f, 0.24f, 0.34f), steel);
            Box(room, "Canal emissivo", new Vector3(centerX, 4.55f, z - 0.18f), new Vector3(19f, 0.045f, 0.07f), accent);
        }

        foreach (float x in new[] { centerX - 11.6f, centerX + 11.6f })
        foreach (float z in new[] { 40f, 60f })
        {
            Box(room, "Pilar de suporte", new Vector3(x, 1.55f, z), new Vector3(0.38f, 3.1f, 0.48f), steel);
            Box(room, "Filete de energia", new Vector3(x, 2.15f, z - 0.27f), new Vector3(0.08f, 1.9f, 0.035f), accent);
        }

        Box(room, "Painel técnico", new Vector3(centerX, 2.05f, 60.57f), new Vector3(6.2f, 1.22f, 0.08f), steel);
        Box(room, "Faixa de identificação", new Vector3(centerX, 2.43f, 60.51f), new Vector3(4.8f, 0.08f, 0.035f), accent);
        for (int i = -2; i <= 2; i++)
            Box(room, "Indicador do painel", new Vector3(centerX + i * 0.72f, 1.88f, 60.5f), new Vector3(0.3f, 0.12f, 0.035f), accent);

        if (name == "Reator") BuildReactor(room, centerX, steel, accent);
        if (name == "Guarnição")
        {
            Box(room, "Escudo de parede", new Vector3(centerX, 1.25f, 39.35f), new Vector3(5.8f, 1.6f, 0.18f), steel);
            Box(room, "Faixa de alerta", new Vector3(centerX, 1.58f, 39.23f), new Vector3(4.6f, 0.1f, 0.04f), accent);
        }
        if (name == "Oficina")
        {
            for (int i = 0; i < 4; i++)
                Box(room, "Caixa de manutenção", new Vector3(centerX - 8.5f + i * 5.7f, 0.85f, 60.48f), new Vector3(1.25f, 1.3f, 0.32f), steel);
        }
    }

    private static void BuildReactor(Transform parent, float centerX, Material steel, Material energy)
    {
        Vector3 core = new Vector3(centerX + 11f, 0f, 50f);
        Cylinder(parent, "Base do reator", core + Vector3.up * 0.12f, 2.8f, 0.24f, steel);
        Cylinder(parent, "Núcleo do reator", core + Vector3.up * 1.45f, 0.82f, 2.5f, energy);
        Cylinder(parent, "Câmara superior", core + Vector3.up * 2.72f, 1.35f, 0.3f, steel);
        Cylinder(parent, "Anel de energia", core + Vector3.up * 0.28f, 2.25f, 0.08f, energy);
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 1.1f;
            Box(parent, "Duto do reator", core + offset + Vector3.up * 1.2f, new Vector3(0.18f, 2.2f, 0.18f), steel, angle);
        }
    }

    private static void BuildForge(Transform root, Material steel, Material ruby, Material gold)
    {
        Transform forge = Group(root, "Forja - coroamento e marcas");
        foreach (float z in new[] { 74f, 90f })
        foreach (float x in new[] { -13f, 13f })
        {
            Box(forge, "Costela monumental", new Vector3(x, 7.6f, z), new Vector3(0.55f, 15.2f, 0.7f), steel);
            Box(forge, "Veio rubro", new Vector3(x * 0.975f, 7.6f, z - 0.39f), new Vector3(0.12f, 11.8f, 0.05f), ruby);
        }

        foreach (float z in new[] { 74f, 82f, 90f })
        {
            Box(forge, "Treliça superior", new Vector3(0f, 16.1f, z), new Vector3(26f, 0.32f, 0.42f), steel);
            Box(forge, "Filete de forja", new Vector3(0f, 15.88f, z - 0.23f), new Vector3(20f, 0.06f, 0.07f), gold);
        }

        for (int i = 0; i < 16; i++)
        {
            float angle = i * 22.5f;
            float radians = angle * Mathf.Deg2Rad;
            Vector3 center = new Vector3(Mathf.Cos(radians) * 10.5f, 0.045f, 82f + Mathf.Sin(radians) * 10.5f);
            Box(forge, "Segmento do círculo de forja", center, new Vector3(2.4f, 0.035f, 0.12f), gold, angle - 90f);
        }
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject item = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar " + name);
        return item.transform;
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, float yaw = 0f)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar " + name);
        item.transform.position = position;
        item.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        item.transform.localScale = size;
        item.GetComponent<Collider>().enabled = false;
        item.GetComponent<Renderer>().sharedMaterial = material;
        return item;
    }

    private static void Cylinder(Transform parent, string name, Vector3 position, float diameter, float height, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        item.name = name;
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar " + name);
        item.transform.position = position;
        item.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
        item.GetComponent<Collider>().enabled = false;
        item.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Material RequireMaterial(string name)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/" + name + ".mat");
        if (material == null) throw new InvalidOperationException("Material ausente: " + name);
        return material;
    }
}

using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AetherWorldIdentitySetup
{
    [MenuItem("BipRPG/Revisão Conceitual 2.0/Identidade das regiões")]
    public static void Dress()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/_Project/Scenes/Main.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abra Main em modo de edição.");
        if (GameObject.Find("AetherWorldIdentity") != null) { Debug.Log("Identidade visual já presente."); return; }
        if (GameObject.Find("AetherWorldExpansion") == null || GameObject.Find("Zona3_Forja") == null)
            throw new InvalidOperationException("Expansão do Pátio ou Forja ausente.");
        GameObject root = Group(null, "AetherWorldIdentity");
        NavMeshModifier modifier = Undo.AddComponent<NavMeshModifier>(root);
        modifier.ignoreFromBuild = true; modifier.applyToChildren = true;
        Material steel = Material("AetherIdentitySteel", new Color(0.11f, 0.19f, 0.23f), Color.black);
        Material cyan = Material("AetherIdentityCyan", new Color(0.08f, 0.64f, 0.8f), new Color(0.03f, 0.6f, 0.85f));
        Material ruby = Material("AetherIdentityRuby", new Color(0.6f, 0.08f, 0.08f), new Color(0.7f, 0.025f, 0.02f));
        Material gold = Material("AetherIdentityGold", new Color(0.72f, 0.41f, 0.12f), new Color(0.45f, 0.16f, 0.025f));

        Transform village = Group(root.transform, "Vila Engrenagem").transform;
        Arch(village, new Vector3(-15f, 0f, -5f), 5f, 4f, steel, cyan);
        Arch(village, new Vector3(15f, 0f, -5f), 5f, 4f, steel, cyan);
        Decorative(village, "Canal de energia", new Vector3(0f, 0.035f, 16f), new Vector3(10f, 0.04f, 0.12f), cyan);
        AddLight(village, new Vector3(-9f, 5f, -8f), new Color(0.3f, 0.75f, 1f), 35f, 16f);

        Transform courtyard = Group(root.transform, "Pátio das Sentinelas").transform;
        Arch(courtyard, new Vector3(-25f, 0f, 50f), 8f, 4f, steel, cyan, 90f);
        Arch(courtyard, new Vector3(25f, 0f, 50f), 8f, 4f, steel, ruby, 90f);
        RoomIdentity(courtyard, "Oficina", -38f, cyan, 1);
        RoomIdentity(courtyard, "Guarnição", 38f, ruby, 2);
        RoomIdentity(courtyard, "Reator", 64f, gold, 3);
        AddLight(courtyard, new Vector3(0f, 5f, 55f), new Color(0.18f, 0.7f, 1f), 28f, 18f);

        Transform forge = Group(root.transform, "Forja Carmesim").transform;
        foreach (float x in new[] { -11f, 11f })
        {
            Decorative(forge, "Coluna monumental", new Vector3(x, 6.5f, 82f), new Vector3(0.6f, 13f, 0.6f), steel);
            Decorative(forge, "Luz da forja", new Vector3(x, 7f, 81.65f), new Vector3(0.16f, 9f, 0.16f), ruby);
        }
        Decorative(forge, "Coroamento", new Vector3(0f, 13f, 82f), new Vector3(22f, 0.6f, 0.6f), steel);
        AddLight(forge, new Vector3(0f, 10f, 86f), new Color(1f, 0.18f, 0.07f), 55f, 22f);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Identidade visual modular criada; colisões e NavMeshes preservadas.");
    }

    public static void DressAndSaveBatch()
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity", OpenSceneMode.Single);
            Dress();
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Falha ao salvar Main.");
            AssetDatabase.SaveAssets();
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static void RoomIdentity(Transform parent, string name, float x, Material accent, int count)
    {
        Transform room = Group(parent, name).transform;
        for (int i = 0; i < count; i++)
            Decorative(room, "Marca de energia", new Vector3(x + (i - (count - 1) * 0.5f) * 2.1f, 3.25f, 60.6f), new Vector3(1.2f, 0.2f, 0.2f), accent);
        Decorative(room, "Trilho de teto", new Vector3(x, 4f, 50f), new Vector3(0.3f, 0.3f, 18f), accent);
    }
    private static void Arch(Transform parent, Vector3 center, float width, float height, Material steel, Material accent, float yaw = 0f)
    {
        Transform arch = Group(parent, "Arco mecânico").transform;
        arch.position = center; arch.rotation = Quaternion.Euler(0f, yaw, 0f);
        DecorativeLocal(arch, "Pilar esquerdo", new Vector3(-width / 2f, height / 2f, 0f), new Vector3(0.45f, height, 0.45f), steel);
        DecorativeLocal(arch, "Pilar direito", new Vector3(width / 2f, height / 2f, 0f), new Vector3(0.45f, height, 0.45f), steel);
        DecorativeLocal(arch, "Viga", new Vector3(0f, height, 0f), new Vector3(width, 0.45f, 0.45f), steel);
        DecorativeLocal(arch, "Faixa", new Vector3(0f, height - 0.3f, -0.25f), new Vector3(width * 0.7f, 0.08f, 0.08f), accent);
    }
    private static void AddLight(Transform parent, Vector3 position, Color color, float intensity, float range)
    {
        GameObject item = Group(parent, "Luz ambiente regional"); item.transform.position = position;
        Light light = Undo.AddComponent<Light>(item); light.type = LightType.Point; light.color = color; light.intensity = intensity; light.range = range; light.shadows = LightShadows.None;
    }
    private static void Decorative(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = name;
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name); Undo.SetTransformParent(item.transform, parent, "Agrupar decoração");
        item.transform.position = position; item.transform.localScale = scale; item.GetComponent<Collider>().enabled = false;
        item.GetComponent<Renderer>().sharedMaterial = material;
    }
    private static void DecorativeLocal(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = name;
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name); Undo.SetTransformParent(item.transform, parent, "Agrupar decoração");
        item.transform.localPosition = position; item.transform.localScale = scale; item.GetComponent<Collider>().enabled = false;
        item.GetComponent<Renderer>().sharedMaterial = material;
    }
    private static GameObject Group(Transform parent, string name)
    {
        GameObject item = new GameObject(name); Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        if (parent != null) Undo.SetTransformParent(item.transform, parent, "Agrupar");
        return item;
    }
    private static Material Material(string name, Color color, Color emission)
    {
        string path = "Assets/_Project/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new InvalidOperationException("Shader URP ausente.");
        material = new Material(shader) { name = name, color = color };
        if (emission != Color.black) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", emission); }
        AssetDatabase.CreateAsset(material, path); return material;
    }
}

using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AetherLandmarksSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Main.unity";

    [MenuItem("BipRPG/Revisão Conceitual 2.0/Marcos e luzes regionais")]
    public static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abra Main em modo de edição.");
        GameObject identity = GameObject.Find("AetherWorldIdentity");
        GameObject lumen = GameObject.Find("Arcano_Lumen");
        if (identity == null || lumen == null || GameObject.Find("AetherWorldExpansion") == null)
            throw new InvalidOperationException("A identidade, a expansão e o Arcano são necessários.");
        if (identity.transform.Find("AetherLandmarks") != null)
        {
            Debug.Log("Marcos regionais já presentes; alterações existentes preservadas.");
            return;
        }
        Material steel = RequireMaterial("AetherIdentitySteel");
        Material cyan = RequireMaterial("AetherIdentityCyan");
        Material gold = RequireMaterial("AetherIdentityGold");
        Undo.SetCurrentGroupName("Adicionar marcos regionais");
        int group = Undo.GetCurrentGroup();
        Transform root = Group(identity.transform, "AetherLandmarks");
        Vector3 center = lumen.transform.position;
        Transform shrine = Group(root, "Marco do Arcano Lumen");
        for (int i = 0; i < 10; i++)
        {
            float angle = i * 36f;
            Vector3 radial = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Box(shrine, "Marca luminosa", center + radial * 2.5f + Vector3.up * 0.045f,
                new Vector3(0.55f, 0.035f, 0.12f), cyan, angle);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 pos = center + new Vector3(side * 3f, 0f, 2.2f);
            Box(shrine, "Coluna do santuário", pos + Vector3.up * 1.4f, new Vector3(0.3f, 2.8f, 0.3f), steel);
            Box(shrine, "Luz do santuário", pos + new Vector3(0f, 2.1f, -0.18f), new Vector3(0.12f, 1.1f, 0.04f), cyan);
        }
        Box(shrine, "Coroa do santuário", center + new Vector3(0f, 3.05f, 2.2f), new Vector3(6.3f, 0.2f, 0.3f), steel);
        Box(shrine, "Insígnia solar", center + new Vector3(0f, 2.8f, 2.02f), new Vector3(0.7f, 0.12f, 0.05f), gold);
        LightAt(root, "Luz da Oficina", new Vector3(-38f, 4.2f, 52f), new Color(0.35f, 0.75f, 1f), 12f, 12f);
        LightAt(root, "Luz da Guarnição", new Vector3(38f, 4.2f, 52f), new Color(1f, 0.22f, 0.16f), 10f, 12f);
        LightAt(root, "Luz do Reator", new Vector3(64f, 4.2f, 52f), new Color(1f, 0.65f, 0.2f), 11f, 12f);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        Debug.Log("Marcos do Arcano e luzes regionais adicionados.");
    }

    public static void BuildAndSaveBatch()
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Build();
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Falha ao salvar Main.");
            Debug.Log("Marcos regionais salvos em Main.");
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static Transform Group(Transform parent, string name)
    {
        GameObject item = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar marcos");
        return item.transform;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, float yaw = 0f)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        Undo.RegisterCreatedObjectUndo(item, "Criar " + name);
        Undo.SetTransformParent(item.transform, parent, "Agrupar marcos");
        item.transform.position = position;
        item.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        item.transform.localScale = scale;
        item.GetComponent<Collider>().enabled = false;
        item.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void LightAt(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        Transform item = Group(parent, name);
        item.position = position;
        Light light = Undo.AddComponent<Light>(item.gameObject);
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    private static Material RequireMaterial(string name)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/" + name + ".mat");
        if (material == null) throw new InvalidOperationException("Material ausente: " + name);
        return material;
    }
}

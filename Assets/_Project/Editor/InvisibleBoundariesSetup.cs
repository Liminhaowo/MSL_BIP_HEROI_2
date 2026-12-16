using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InvisibleBoundariesSetup
{
    private const float Height = 8f;
    private const float Thickness = 0.5f;
    private const string MainPath = "Assets/_Project/Scenes/Main.unity";

    [MenuItem("BipRPG/Revisão 5.1/Preparar limites invisíveis")]
    public static void Prepare()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != MainPath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abra Main em modo de edição.");
        if (GameObject.Find("InvisibleBoundaries") != null)
        {
            Debug.Log("InvisibleBoundaries já existe; limites preservados.");
            return;
        }
        Physics.SyncTransforms();
        Bounds village = Floor("Chao_Vila");
        Bounds courtyard = Floor("Chao_Patio");
        Bounds corridor = Floor("Chao_Corredor");
        Bounds bridge = Floor("Ponte_Forja");
        GameObject arena = Require("Arena_Forja");
        Collider arenaCollider = arena.GetComponents<Collider>().FirstOrDefault(item => item.enabled && !item.isTrigger);
        if (arenaCollider == null) throw new InvalidOperationException("Arena sem collider ativo.");
        List<Vector2> hull = TopHull(arena);
        float leftJoin = LowerIntersection(hull, bridge.min.x, bridge.min.z, bridge.max.z);
        float rightJoin = LowerIntersection(hull, bridge.max.x, bridge.min.z, bridge.max.z);
        if (corridor.min.x <= village.min.x || corridor.max.x >= village.max.x ||
            corridor.min.x <= courtyard.min.x || corridor.max.x >= courtyard.max.x ||
            bridge.min.x <= courtyard.min.x || bridge.max.x >= courtyard.max.x ||
            Mathf.Abs(corridor.min.z - village.max.z) > 0.1f ||
            corridor.max.z < courtyard.min.z || bridge.min.z > courtyard.max.z)
            throw new InvalidOperationException("As superfícies não possuem as conexões esperadas; confira a geometria antes de continuar.");
        int layer = EnsureLayer();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar limites invisíveis");
        GameObject root = Group(null, "InvisibleBoundaries");
        Undo.AddComponent<PlayerBoundaryPhysics>(root);
        NavMeshModifier modifier = Undo.AddComponent<NavMeshModifier>(root);
        modifier.ignoreFromBuild = true;
        modifier.applyToChildren = true;
        Transform v = Group(root.transform, "VillageBoundaries").transform;
        Transform c = Group(root.transform, "CourtyardBoundaries").transform;
        Transform r = Group(root.transform, "CorridorBoundaries").transform;
        Transform f = Group(root.transform, "ForgeBoundaries").transform;
        int count = 0;
        Action<Transform, Vector2, Vector2, Vector2, float> wall = (parent, a, b, normal, top) =>
        {
            if ((b - a).sqrMagnitude < 0.0001f) return;
            GameObject item = new GameObject("Boundary_" + (++count).ToString("00"));
            Undo.RegisterCreatedObjectUndo(item, "Criar parede invisível");
            Undo.SetTransformParent(item.transform, parent, "Agrupar limites");
            item.layer = layer;
            Vector2 mid = (a + b) * 0.5f + normal.normalized * (Thickness * 0.5f);
            item.transform.position = new Vector3(mid.x, top - 1f + Height * 0.5f, mid.y);
            Vector2 dir = (b - a).normalized;
            item.transform.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
            BoxCollider collider = Undo.AddComponent<BoxCollider>(item);
            collider.isTrigger = false;
            collider.size = new Vector3(Thickness, Height, (b - a).magnitude + Thickness);
        };
        float x0 = village.min.x, x1 = village.max.x, z0 = village.min.z, z1 = village.max.z;
        wall(v, V(x0,z0), V(x0,z1), V(-1,0), village.max.y);
        wall(v, V(x1,z0), V(x1,z1), V(1,0), village.max.y);
        wall(v, V(x0,z0), V(x1,z0), V(0,-1), village.max.y);
        wall(v, V(x0,z1), V(corridor.min.x,z1), V(0,1), village.max.y);
        wall(v, V(corridor.max.x,z1), V(x1,z1), V(0,1), village.max.y);
        x0 = courtyard.min.x; x1 = courtyard.max.x; z0 = courtyard.min.z; z1 = courtyard.max.z;
        wall(c, V(x0,z0), V(x0,z1), V(-1,0), courtyard.max.y);
        wall(c, V(x1,z0), V(x1,z1), V(1,0), courtyard.max.y);
        wall(c, V(x0,z0), V(corridor.min.x,z0), V(0,-1), courtyard.max.y);
        wall(c, V(corridor.max.x,z0), V(x1,z0), V(0,-1), courtyard.max.y);
        wall(c, V(x0,z1), V(bridge.min.x,z1), V(0,1), courtyard.max.y);
        wall(c, V(bridge.max.x,z1), V(x1,z1), V(0,1), courtyard.max.y);
        wall(r, V(corridor.min.x,village.max.z), V(corridor.min.x,courtyard.min.z), V(-1,0), corridor.max.y);
        wall(r, V(corridor.max.x,village.max.z), V(corridor.max.x,courtyard.min.z), V(1,0), corridor.max.y);
        wall(r, V(bridge.min.x,courtyard.max.z), V(bridge.min.x,leftJoin), V(-1,0), bridge.max.y);
        wall(r, V(bridge.max.x,courtyard.max.z), V(bridge.max.x,rightJoin), V(1,0), bridge.max.y);
        for (int i = 0; i < hull.Count; i++)
        {
            Vector2 a = hull[i], b = hull[(i + 1) % hull.Count];
            Vector2 d = (b - a).normalized;
            Vector2 outward = new Vector2(d.y, -d.x);
            if (InsideInterval(a, b, bridge, out float enter, out float exit))
            {
                wall(f, a, Vector2.Lerp(a, b, enter), outward, arenaCollider.bounds.max.y);
                wall(f, Vector2.Lerp(a, b, exit), b, outward, arenaCollider.bounds.max.y);
            }
            else wall(f, a, b, outward, arenaCollider.bounds.max.y);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        Debug.Log($"Limites invisíveis criados: {count}; altura {Height} m; espessura {Thickness} m; contorno da Forja: {hull.Count} vértices; junções z={leftJoin:F3}/{rightJoin:F3}.");
    }

    public static void PrepareAndSaveBatch()
    {
        Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        Prepare();
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Não foi possível salvar Main.");
    }
    private static GameObject Require(string name)
    {
        GameObject result = GameObject.Find(name);
        return result != null ? result : throw new InvalidOperationException("Superfície ausente: " + name);
    }
    private static Bounds Floor(string name)
    {
        GameObject item = Require(name);
        if (Quaternion.Angle(item.transform.rotation, Quaternion.identity) > 0.01f)
            throw new InvalidOperationException("Piso rotacionado requer inspeção: " + name);
        Collider collider = item.GetComponent<Collider>();
        if (collider == null || !collider.enabled) throw new InvalidOperationException("Piso sem collider: " + name);
        return collider.bounds;
    }
    private static GameObject Group(Transform parent, string name)
    {
        GameObject item = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(item, "Criar grupo de limites");
        if (parent != null) Undo.SetTransformParent(item.transform, parent, "Agrupar limites");
        return item;
    }
    private static int EnsureLayer()
    {
        int existing = LayerMask.NameToLayer(PlayerBoundaryPhysics.LayerName);
        if (existing >= 0) return existing;
        UnityEngine.Object asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        SerializedObject tags = new SerializedObject(asset);
        SerializedProperty layers = tags.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;
            Undo.RecordObject(asset, "Criar layer de limites");
            slot.stringValue = PlayerBoundaryPhysics.LayerName;
            tags.ApplyModifiedProperties();
            return i;
        }
        throw new InvalidOperationException("Não há layer livre para os limites.");
    }
    private static List<Vector2> TopHull(GameObject arena)
    {
        MeshFilter filter = arena.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) throw new InvalidOperationException("Malha da Forja ausente.");
        Vector3[] vertices = filter.sharedMesh.vertices;
        if (vertices.Length == 0) throw new InvalidOperationException("A malha da Forja não tem vértices.");
        float top = vertices.Max(point => arena.transform.TransformPoint(point).y);
        List<Vector2> points = new List<Vector2>();
        foreach (Vector3 vertex in vertices)
        {
            Vector3 world = arena.transform.TransformPoint(vertex);
            if (Mathf.Abs(world.y - top) > 0.001f) continue;
            Vector2 point = V(world.x, world.z);
            if (!points.Any(other => (other - point).sqrMagnitude < 0.000001f)) points.Add(point);
        }
        points.Sort((a,b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        if (points.Count < 3) throw new InvalidOperationException("Contorno superior da Forja indisponível.");
        List<Vector2> hull = new List<Vector2>();
        foreach (Vector2 point in points)
        {
            while (hull.Count >= 2 && Cross(hull[hull.Count-2], hull[hull.Count-1], point) <= 0f) hull.RemoveAt(hull.Count-1);
            hull.Add(point);
        }
        int lower = hull.Count;
        for (int i = points.Count - 2; i >= 0; i--)
        {
            Vector2 point = points[i];
            while (hull.Count > lower && Cross(hull[hull.Count-2], hull[hull.Count-1], point) <= 0f) hull.RemoveAt(hull.Count-1);
            hull.Add(point);
        }
        hull.RemoveAt(hull.Count-1);
        return hull;
    }
    private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
    private static Vector2 V(float x, float z) => new Vector2(x,z);
    private static float LowerIntersection(List<Vector2> hull, float x, float minZ, float maxZ)
    {
        float best = float.PositiveInfinity;
        for (int i = 0; i < hull.Count; i++)
        {
            Vector2 a = hull[i], b = hull[(i+1)%hull.Count];
            if (Mathf.Abs(b.x-a.x) < 0.00001f || x < Mathf.Min(a.x,b.x) || x > Mathf.Max(a.x,b.x)) continue;
            float z = Mathf.Lerp(a.y, b.y, (x-a.x)/(b.x-a.x));
            if (z >= minZ - 0.01f && z <= maxZ + 0.01f) best = Mathf.Min(best,z);
        }
        if (float.IsInfinity(best)) throw new InvalidOperationException("A ponte não intersecta o contorno da Forja em x=" + x);
        return best;
    }
    private static bool InsideInterval(Vector2 a, Vector2 b, Bounds bounds, out float enter, out float exit)
    {
        enter = 0f; exit = 1f;
        Vector2 d = b-a;
        return Clip(-d.x, a.x-bounds.min.x, ref enter, ref exit) &&
               Clip(d.x, bounds.max.x-a.x, ref enter, ref exit) &&
               Clip(-d.y, a.y-bounds.min.z, ref enter, ref exit) &&
               Clip(d.y, bounds.max.z-a.y, ref enter, ref exit) && enter < exit;
    }
    private static bool Clip(float p, float q, ref float enter, ref float exit)
    {
        if (Mathf.Abs(p) < 0.000001f) return q >= 0f;
        float t = q/p;
        if (p < 0f) { if (t > exit) return false; enter = Mathf.Max(enter,t); }
        else { if (t < enter) return false; exit = Mathf.Min(exit,t); }
        return true;
    }
}

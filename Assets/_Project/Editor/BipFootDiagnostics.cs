using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BipFootDiagnostics
{
    private const string PrefabPath = "Assets/_Project/Prefabs/Characters/Bip.prefab";
    private static Vector3[] referenceVertices;

    [MenuItem("BipRPG/Revisão Conceitual 2.0/Medir solas de Bip")]
    public static void Measure()
    {
        GameObject actor = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Animator animator = actor.GetComponentInChildren<Animator>(true);
            SkinnedMeshRenderer renderer = actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (animator == null || renderer == null || renderer.sharedMesh == null)
                throw new InvalidOperationException("Animator ou malha de Bip ausente.");
            Debug.Log($"[Solas Bip] Avatar válido={animator.avatar != null && animator.avatar.isValid}; humanoide={animator.isHuman}; malha={renderer.sharedMesh.name}");
            Debug.Log($"[Solas Bip] raiz visual={animator.transform.name}, pai={(animator.transform.parent != null ? animator.transform.parent.name : "nenhum")}, local={animator.transform.localPosition.ToString("F4")}");
            animator.Rebind(); animator.Update(0f);
            Mesh reference = new Mesh();
            renderer.BakeMesh(reference);
            referenceVertices = reference.vertices;
            UnityEngine.Object.DestroyImmediate(reference);
            BoneWeight[] weights = renderer.sharedMesh.boneWeights;
            int blended = weights.Count(w => Mathf.Max(Mathf.Max(w.weight0, w.weight1), Mathf.Max(w.weight2, w.weight3)) < 0.9f);
            Debug.Log($"[Rig Bip] vértices={weights.Length}; com influência distribuída={blended}");
            foreach (var group in weights.GroupBy(w => DominantName(renderer.bones, w)).OrderByDescending(g => g.Count()).Take(12))
                Debug.Log($"[Rig Bip] influência principal {group.Key}: {group.Count()} vértices");
            LogPose(renderer, "repouso após Rebind");
            for (int i = 0; i < 8; i++)
            {
                float time = i / 8f;
                animator.Play("Run", 0, time);
                animator.Update(0f);
                LogPose(renderer, "corrida " + time.ToString("F3") + ", modelo=" + animator.transform.localPosition.ToString("F4"));
            }
        }
        finally { referenceVertices = null; PrefabUtility.UnloadPrefabContents(actor); }
    }

    private static void LogPose(SkinnedMeshRenderer renderer, string label)
    {
        Mesh baked = new Mesh();
        try
        {
            renderer.BakeMesh(baked);
            Vector3[] vertices = baked.vertices;
            BoneWeight[] weights = renderer.sharedMesh.boneWeights;
            Transform[] bones = renderer.bones;
            if (weights.Length != vertices.Length) throw new InvalidOperationException("Pesos da malha não disponíveis para medição.");
            List<float> left = new List<float>(), right = new List<float>();
            for (int i = 0; i < vertices.Length; i++)
            {
                BoneWeight w = weights[i];
                float l = Weight(bones, w.boneIndex0, w.weight0, true) + Weight(bones, w.boneIndex1, w.weight1, true) +
                          Weight(bones, w.boneIndex2, w.weight2, true) + Weight(bones, w.boneIndex3, w.weight3, true);
                float r = Weight(bones, w.boneIndex0, w.weight0, false) + Weight(bones, w.boneIndex1, w.weight1, false) +
                          Weight(bones, w.boneIndex2, w.weight2, false) + Weight(bones, w.boneIndex3, w.weight3, false);
                float height = renderer.transform.TransformPoint(vertices[i]).y;
                if (l >= 0.5f) left.Add(height);
                if (r >= 0.5f) right.Add(height);
            }
            left.Sort(); right.Sort();
            Debug.Log($"[Solas Bip] {label}: pé esquerdo {Describe(left)}; pé direito {Describe(right)}");
            if (referenceVertices != null && referenceVertices.Length == vertices.Length)
            {
                int[] triangles = renderer.sharedMesh.triangles;
                List<float> stretch = new List<float>();
                List<float> headStretch = new List<float>();
                for (int i = 0; i + 2 < triangles.Length; i += 3)
                {
                    AddStretch(stretch, triangles[i], triangles[i + 1], vertices);
                    AddStretch(stretch, triangles[i + 1], triangles[i + 2], vertices);
                    AddStretch(stretch, triangles[i + 2], triangles[i], vertices);
                    AddHeadStretch(headStretch, triangles[i], triangles[i + 1], vertices, weights, bones);
                    AddHeadStretch(headStretch, triangles[i + 1], triangles[i + 2], vertices, weights, bones);
                    AddHeadStretch(headStretch, triangles[i + 2], triangles[i], vertices, weights, bones);
                }
                stretch.Sort();
                if (stretch.Count > 0)
                    Debug.Log($"[Rig Bip] {label}: desvio de arestas mediana={stretch[stretch.Count / 2]:P1}; P95={stretch[Mathf.Min(stretch.Count - 1, stretch.Count * 95 / 100)]:P1}");
                headStretch.Sort();
                if (headStretch.Count > 0)
                    Debug.Log($"[Rig Bip] {label}: arestas da cabeça mediana={headStretch[headStretch.Count / 2]:P1}; P95={headStretch[Mathf.Min(headStretch.Count - 1, headStretch.Count * 95 / 100)]:P1}");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(baked); }
    }
    private static void AddHeadStretch(List<float> values, int a, int b, Vector3[] vertices, BoneWeight[] weights, Transform[] bones)
    {
        if (DominantName(bones, weights[a]).ToLowerInvariant().Contains("head") && DominantName(bones, weights[b]).ToLowerInvariant().Contains("head"))
            AddStretch(values, a, b, vertices);
    }
    private static string DominantName(Transform[] bones, BoneWeight weight)
    {
        int index = weight.boneIndex0;
        float maximum = weight.weight0;
        if (weight.weight1 > maximum) { maximum = weight.weight1; index = weight.boneIndex1; }
        if (weight.weight2 > maximum) { maximum = weight.weight2; index = weight.boneIndex2; }
        if (weight.weight3 > maximum) index = weight.boneIndex3;
        return index >= 0 && index < bones.Length && bones[index] != null ? bones[index].name : "ausente";
    }
    private static void AddStretch(List<float> values, int a, int b, Vector3[] current)
    {
        float original = Vector3.Distance(referenceVertices[a], referenceVertices[b]);
        if (original > 0.001f) values.Add(Mathf.Abs(Vector3.Distance(current[a], current[b]) / original - 1f));
    }
    private static float Weight(Transform[] bones, int index, float weight, bool left)
    {
        if (weight <= 0f || index < 0 || index >= bones.Length || bones[index] == null) return 0f;
        string name = bones[index].name.ToLowerInvariant();
        string side = left ? "left" : "right";
        return name.Contains(side) && (name.Contains("foot") || name.Contains("toe")) ? weight : 0f;
    }
    private static string Describe(List<float> values)
    {
        if (values.Count == 0) return "sem vértices ponderados";
        return $"vértices={values.Count}, mínimo={values[0]:F4}, percentil10={values[Mathf.Min(values.Count - 1, values.Count / 10)]:F4}";
    }
}

using System;
using UnityEditor;
using UnityEngine;

public static class BipHeadSkinSetup
{
    private const string PrefabPath = "Assets/_Project/Prefabs/Characters/Bip.prefab";
    private const string MeshPath = "Assets/_Project/Art/Characters/Bip_HeadSkin.asset";

    [MenuItem("BipRPG/Revisão Conceitual 2.0/Refinar malha da cabeça")]
    public static void Refine()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            SkinnedMeshRenderer renderer = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (renderer == null || renderer.sharedMesh == null) throw new InvalidOperationException("Malha visual de Bip ausente.");
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing != null)
            {
                if (renderer.sharedMesh == existing) { Debug.Log("Malha da cabeça já refinada."); return; }
                throw new InvalidOperationException("Já existe uma malha derivada que não está atribuída; preserve-a para inspeção.");
            }
            int head = Array.FindIndex(renderer.bones, bone => bone != null && bone.name == "Head");
            if (head < 0) throw new InvalidOperationException("Osso Head não encontrado.");
            Mesh derived = UnityEngine.Object.Instantiate(renderer.sharedMesh);
            derived.name = "Bip Head Skin";
            BoneWeight[] weights = derived.boneWeights;
            int changed = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                BoneWeight original = weights[i];
                int[] indices = { original.boneIndex0, original.boneIndex1, original.boneIndex2, original.boneIndex3 };
                float[] values = { original.weight0, original.weight1, original.weight2, original.weight3 };
                int slot = Array.IndexOf(indices, head);
                if (slot < 0 || values[slot] < 0.55f) continue;
                float old = values[slot];
                float blend = 0.7f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.9f, old));
                float updated = Mathf.Lerp(old, 1f, blend);
                if (updated - old < 0.0001f) continue;
                float otherScale = (1f - updated) / Mathf.Max(0.00001f, 1f - old);
                for (int j = 0; j < values.Length; j++) values[j] = j == slot ? updated : values[j] * otherScale;
                Array.Sort(values, indices);
                Array.Reverse(values); Array.Reverse(indices);
                weights[i] = new BoneWeight { boneIndex0 = indices[0], boneIndex1 = indices[1], boneIndex2 = indices[2], boneIndex3 = indices[3],
                    weight0 = values[0], weight1 = values[1], weight2 = values[2], weight3 = values[3] };
                changed++;
            }
            if (changed == 0) throw new InvalidOperationException("Nenhum peso adequado foi encontrado.");
            derived.boneWeights = weights;
            AssetDatabase.CreateAsset(derived, MeshPath);
            Undo.RecordObject(renderer, "Ajustar pesos da cabeça");
            renderer.sharedMesh = derived;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) == null) throw new InvalidOperationException("Falha ao salvar o prefab de Bip.");
            AssetDatabase.SaveAssets();
            Debug.Log($"Pesos ajustados suavemente em {changed} vértices da cabeça; FBX original preservado.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static void RefineBatch()
    {
        try { Refine(); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}

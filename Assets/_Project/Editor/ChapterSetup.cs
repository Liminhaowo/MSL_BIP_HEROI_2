using UnityEditor;
using UnityEngine;

public static class ChapterSetup
{
    [MenuItem("BipRPG/Capítulo I/Preparar Despertar Solar")]
    public static void PrepareSolar()
    {
        const string path = "Assets/_Project/Prefabs/Characters/Bip.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<SolarAwakening>() != null) return;
            Undo.AddComponent<SolarAwakening>(root);
            if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                throw new System.InvalidOperationException("Não foi possível salvar o prefab Bip.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

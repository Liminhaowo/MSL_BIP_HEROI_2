using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CombatRevisionSetup
{
    [MenuItem("BipRPG/Revisão 2.0/Configurar combate na cena")]
    public static void ConfigurarCena()
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (PlayerCombat combat in root.GetComponentsInChildren<PlayerCombat>(true))
            {
                Undo.RecordObject(combat, "Ajustar recarga do Pulso");
                combat.pulseCooldown = 0.5f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(combat);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    public static void AtualizarCenasEmCopia()
    {
        string[] paths = { "Assets/_Project/Scenes/Main.unity", "Assets/_Project/Scenes/CharacterShowcase.unity" };
        foreach (string path in paths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ConfigurarCena();
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("Não foi possível salvar " + path);
        }
    }
}

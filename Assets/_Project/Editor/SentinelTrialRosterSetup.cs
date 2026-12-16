using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SentinelTrialRosterSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
    private const int RequiredSentinelCount = 12;

    [MenuItem("BipRPG/Revisão Conceitual 2.0/Registrar sentinelas da provação")]
    public static void Configure()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abra Main em modo de edição.");
        CampaignStatus[] status = UnityEngine.Object.FindObjectsByType<CampaignStatus>(FindObjectsInactive.Include)
            .Where(item => item.gameObject.scene == scene).ToArray();
        GameObject group = GameObject.Find("Sentinelas_Rubras");
        if (status.Length != 1 || group == null) throw new InvalidOperationException("HUD ou grupo de sentinelas não encontrado.");
        if (status[0].GetComponent<SentinelTrialRoster>() != null)
        {
            Debug.Log("Registro já existente; referências preservadas.");
            return;
        }
        SentinelAI[] sentinels = group.GetComponentsInChildren<SentinelAI>(true).OrderBy(item => item.name).ToArray();
        Health[] health = sentinels.Select(item => item.GetComponent<Health>()).ToArray();
        if (health.Length != RequiredSentinelCount || health.Any(item => item == null) || health.Distinct().Count() != RequiredSentinelCount)
            throw new InvalidOperationException("O registro exige 12 sentinelas da provação com Health distinto no grupo. Preserve o registro existente se houver sentinelas fora dele.");
        SentinelTrialRoster roster = Undo.AddComponent<SentinelTrialRoster>(status[0].gameObject);
        Undo.RecordObject(roster, "Registrar sentinelas da provação");
        roster.sentinels = health;
        EditorUtility.SetDirty(roster);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("12 sentinelas da provação registradas na campanha.");
    }

    public static void ConfigureAndSaveBatch()
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Configure();
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Falha ao salvar Main.");
            Debug.Log("Registro da provação salvo em Main.");
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}

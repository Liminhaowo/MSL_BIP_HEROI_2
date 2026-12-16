using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class BuildMenu
{
    private const string MainScene = "Assets/_Project/Scenes/Main.unity";
    private const string OutputDirectory = "Builds/BIP_Beta_0.9";
    private const string ExecutablePath = OutputDirectory + "/BIP.exe";

    [MenuItem("BipRPG/Build/Beta Windows")]
    public static void BuildWindows()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("Build cancelado ao salvar as cenas.");
            return;
        }

        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (scene.isDirty)
            {
                Debug.LogWarning("Build cancelado: há cenas abertas sem salvar.");
                return;
            }
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null)
            throw new FileNotFoundException("Cena principal não encontrada.", MainScene);

        // O menu e a campanha compartilham Main; não há MainMenu separada.
        string[] scenes = { MainScene };
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
        PlayerSettings.productName = "BIP – A Última Centelha";
        PlayerSettings.bundleVersion = "0.9.0-beta";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory(OutputDirectory);
        var timer = Stopwatch.StartNew();
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = ExecutablePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        timer.Stop();
        var summary = report.summary;
        Debug.Log($"Beta Windows: {summary.result}. Tempo: {timer.Elapsed}. " +
                  $"Tamanho informado: {summary.totalSize / (1024.0 * 1024.0):F2} MiB. " +
                  $"Erros: {summary.totalErrors}. Saída: {ExecutablePath}");
        if (summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Build Windows falhou: {summary.result}");
    }
}

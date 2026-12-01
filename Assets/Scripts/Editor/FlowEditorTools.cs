#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FLow;

public static class FlowEditorTools
{
    [MenuItem("FLow/Rebuild Main Scene")]
    public static void BuildScene()
    {
        const string path = "Assets/Scenes/Game.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var boot = new GameObject("FLow Bootstrap");
        boot.AddComponent<FlowBootstrap>();
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("FLow: rebuilt " + path + ". Press Play to start.");
    }

    [MenuItem("FLow/Validate Level Database")]
    public static void ValidateLevels()
    {
        int success = 0;
        int failed = 0;
        int variants = 0;
        string baseFolder = Path.Combine(Application.streamingAssetsPath, "Levels");
        foreach (string variant in new [] { "A" })
        {
            variants++;
            for (int level = 1; level <= FlowLevelRepository.MaxLevel; level++)
            {
                string path = Path.Combine(baseFolder, variant + "_level_" + level.ToString("000") + ".json");
                try
                {
                    var raw = File.ReadAllText(path);
                    var data = JsonUtility.FromJson<LevelDefinition>(raw);
                    if (data == null || data.topGrid == null || data.queueGrid == null || data.tray == null ||
                        data.topGrid.blocks == null || data.queueGrid.initialBlocks == null)
                        throw new Exception("Missing required data fields");
                    success++;
                }
                catch (Exception ex)
                {
                    failed++;
                    Debug.LogError("Error in " + path + ": " + ex.Message);
                }
            }
        }
        Debug.Log("FLow level validation complete: " + success + " OK, " + failed + " FAILED across " + variants + " variants.");
        EditorUtility.DisplayDialog("FLow validation", success + " OK / " + failed + " FAILED", "OK");
    }

    [MenuItem("FLow/Open Project README")]
    public static void OpenReadme()
    {
        EditorUtility.RevealInFinder(Path.GetFullPath("README_VI.md"));
    }
}
#endif

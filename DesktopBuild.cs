using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class DesktopBuild
{
    const string ScenePath = "Assets/Scenes/Valley.unity";
    [InitializeOnLoadMethod]
    static void InitializeScene()
    {
        EditorApplication.delayCall += () => {
            if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode)
                CreateScene();
        };
    }
    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(ScenePath)) {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Yuva Koy Tycoon";
        PlayerSettings.companyName = "Yuva";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.fullScreenMode = UnityEngine.FullScreenMode.Windowed;
    }

    public static void Windows()
    {
        CreateScene();
        Directory.CreateDirectory("Builds/Windows");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/Valley.unity" },
            locationPathName = "Builds/Windows/Yuva.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed: " + report.summary.result);
    }

    [MenuItem("Yuva/Windows uygulamasini olustur")]
    static void BuildMenu() { Windows(); }
}

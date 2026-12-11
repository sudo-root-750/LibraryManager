#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

// Runs automatically the first time the project opens:
// creates Assets/Scenes/Main.unity, adds it to Build Settings and applies Android settings.
// You can also run it manually from the menu: Library > Setup Project.
[InitializeOnLoad]
public static class ProjectSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static ProjectSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(ScenePath)) Setup();
        };
    }

    [MenuItem("Library/Setup Project")]
    public static void Setup()
    {
        Directory.CreateDirectory("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "MyCompany";
        PlayerSettings.productName = "Library Manager";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mycompany.librarymanager");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        AssetDatabase.SaveAssets();
        Debug.Log("Library Manager: project setup finished. Press Play to test.");
    }

    [MenuItem("Library/Build APK")]
    public static void BuildApk()
    {
        if (!File.Exists(ScenePath)) Setup();
        Directory.CreateDirectory("Builds");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/LibraryManager.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildPipeline.BuildPlayer(options);
    }
}
#endif

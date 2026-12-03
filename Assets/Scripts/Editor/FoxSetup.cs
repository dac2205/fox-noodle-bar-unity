#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FoxNoodle.EditorTools
{
    /// <summary>
    /// One-time project setup: creates the (empty) Main scene, registers it in Build Settings,
    /// and configures Player Settings. Also adds one-click build menu items.
    /// </summary>
    [InitializeOnLoad]
    public static class FoxSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static FoxSetup() { EditorApplication.delayCall += () => { if (!File.Exists(ScenePath)) Setup(); }; }

        [MenuItem("Fox Noodle/1. Setup Project")]
        public static void Setup()
        {
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "FoxNoodle";
            PlayerSettings.productName = "Fox Noodle Bar";
            PlayerSettings.bundleVersion = "2.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.foxnoodle.bar.unity");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // simplest hosting (Cloudflare etc.)
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("Fox Noodle: project setup done. Press Play, or use menu Fox Noodle > Build.");
        }

        [MenuItem("Fox Noodle/2. Build Android APK")]
        public static void BuildAndroid() => Build(BuildTarget.Android, "Builds/Android/FoxNoodleBar.apk");

        [MenuItem("Fox Noodle/3. Build WebGL")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/WebGL");

        static void Build(BuildTarget target, string path)
        {
            Setup();
            var opts = new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target, options = BuildOptions.None };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"Fox Noodle build {target}: {report.summary.result} → {path}");
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
        }

        // For command-line builds:  Unity -batchmode -quit -projectPath . -executeMethod FoxNoodle.EditorTools.FoxSetup.CI_Android
        public static void CI_Android() => BuildAndroid();
        public static void CI_WebGL() => BuildWebGL();
    }
}
#endif

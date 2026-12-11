using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fener.EditorTools
{
    public static class FenerBuild
    {
        public static string LastResult = "";

        /// Google Play friendly Android settings: IL2CPP, ARM64, portrait.
        [MenuItem("Fener/Android Ayarlarını Uygula")]
        public static string ConfigureAndroid()
        {
            PlayerSettings.companyName = "Samurkas";
            PlayerSettings.productName = "Fogwatch";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.samurkas.fogwatch");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.runInBackground = false;

            // make sure the main scene is in the build
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0 || !File.Exists(scenes[0].path))
            {
                var guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
                if (guids.Length > 0)
                    EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(AssetDatabase.GUIDToAssetPath(guids[0]), true) };
            }
            AssetDatabase.SaveAssets();
            return "android configured: " + EditorBuildSettings.scenes[0].path;
        }

        /// Test APK (debug-signed). For Google Play use BuildAab with an upload keystore.
        [MenuItem("Fener/Test APK Derle")]
        public static void BuildTestApk() => Build(false);

        public static void Build(bool aab)
        {
            Directory.CreateDirectory("Builds");
            File.WriteAllText("Builds/last_build.txt", "started " + System.DateTime.Now);
            FenerDevTools.BakeMaterials();
            ConfigureAndroid();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = aab;
            Directory.CreateDirectory("Builds");
            var opts = new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = aab ? "Builds/Fogwatch.aab" : "Builds/Fogwatch-test.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            LastResult = $"{s.result} size={(File.Exists(opts.locationPathName) ? new FileInfo(opts.locationPathName).Length : 0) / (1024 * 1024f):F1}MB errors={s.totalErrors} time={s.totalTime} path={opts.locationPathName}";
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) LastResult += "\n  " + m.content;
            File.WriteAllText("Builds/last_build.txt", LastResult);
            Debug.Log("[FenerBuild] " + LastResult);
        }
    }
}

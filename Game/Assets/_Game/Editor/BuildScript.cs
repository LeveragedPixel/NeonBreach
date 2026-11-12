using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonBreach.EditorTools
{
    /// <summary>
    /// Headless project setup and Windows build. Run with
    /// -batchmode -nographics -executeMethod NeonBreach.EditorTools.BuildScript.BuildWindows
    /// </summary>
    public static class BuildScript
    {
        const string Scene = "Assets/Scenes/Main.unity";
        const string VolumePath = "Assets/Resources/NeonVolume.asset";

        [MenuItem("NEON BREACH/Build Windows")]
        public static void BuildWindows()
        {
            Setup();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Build"));
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-buildOut") outDir = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = Path.Combine(outDir, "NeonBreach.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("BUILD RESULT: " + report.summary.result + " errors=" + report.summary.totalErrors + " size=" + report.summary.totalSize + " path=" + opts.locationPathName);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Everything the code-built game needs from the editor side. Safe to run again.</summary>
        [MenuItem("NEON BREACH/Setup Project")]
        public static void Setup()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            PlayerSettings.productName = "NEON BREACH";
            PlayerSettings.companyName = "Leveraged Pixel Studios";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            EnsureVolume();
            EnsureScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("SETUP DONE");
        }

        /// <summary>The bloom profile is saved as an asset so URP keeps the bloom shaders in the build.</summary>
        static void EnsureVolume()
        {
            Directory.CreateDirectory("Assets/Resources");
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, VolumePath); }
            Game.ConfigureProfile(prof);
            foreach (var c in prof.components) { if (!AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, prof); c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; }
            EditorUtility.SetDirty(prof);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The game builds itself in code, so the scene is empty.</summary>
        static void EnsureScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene) != null) return;
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, Scene);
            Debug.Log("Created empty scene " + Scene);
        }
    }
}

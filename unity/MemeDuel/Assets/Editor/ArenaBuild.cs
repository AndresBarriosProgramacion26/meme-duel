using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

namespace MemeDuel
{
    public static class ArenaBuild
    {
        public const string Startup = "Assets/Arena.unity";
        [MenuItem("Meme Duel/Set up project")]
        public static void Configure()
        {
            PlayerSettings.companyName = "Meme Duel";
            PlayerSettings.productName = "Meme Duel";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/GameArt/app-icon.png");
            if(icon!=null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] {icon},IconKind.Any);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            if (!File.Exists(Startup))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, Startup);
            }
            EditorBuildSettings.scenes = new [] { new EditorBuildSettingsScene(Startup, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Meme Duel • configured Unity " + Application.unityVersion);
        }

        [MenuItem("Meme Duel/Build Windows")]
        public static void BuildWindows() => Build(false);

        [MenuItem("Meme Duel/Build loopback tests")]
        public static void BuildRoomLab() => Build(true);

        public static void BuildTimings()
        {
            bool previous=PlayerSettings.enableFrameTimingStats;
            try { PlayerSettings.enableFrameTimingStats=true;Build(false,true); }
            finally { PlayerSettings.enableFrameTimingStats=previous;AssetDatabase.SaveAssets(); }
        }

        static void Build(bool lab,bool timings=false)
        {
            Configure();
            if (!File.Exists("Assets/Plugins/x86_64/meme_duel_core.dll"))
                throw new FileNotFoundException("Build the Rust core with scripts/arena/build.ps1 first.");
            var folder = Path.GetFullPath("../../arena/out/"+(lab?"RoomLab":timings?"Timings":"Windows"));
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new [] { Startup },
                locationPathName = Path.Combine(folder, "MemeDuel.exe"),
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = lab ? new [] { "DUEL_ROOM_LAB" } : System.Array.Empty<string>(),
                options = BuildOptions.None
            });
            var result = report.summary;
            if (result.result != BuildResult.Succeeded)
                throw new System.Exception("Build failed with " + result.totalErrors + " error(s)");
            Debug.Log("Meme Duel • Windows • " + result.totalSize + " bytes • " + result.totalWarnings + " warnings");
        }
    }
}

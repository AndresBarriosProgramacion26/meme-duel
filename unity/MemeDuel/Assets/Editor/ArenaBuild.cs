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
            PlayerSettings.bundleVersion = "0.2.0";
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

        // Keep the PDB reference in the shipped assembly independent of the
        // local checkout. Developer builds retain their usual debug paths.
        static BuildReport BuildPackage(BuildPlayerOptions options)
        {
            var target=UnityEditor.Build.NamedBuildTarget.Standalone;
            var original=PlayerSettings.GetAdditionalCompilerArguments(target);
            var flags=new System.Collections.Generic.List<string>(original);
            var source=Path.GetFullPath("../..").Replace(",",",,").Replace("=","==");
            // Unity writes additional arguments into a Roslyn response file.
            // Keep the entire mapping together when the checkout contains spaces.
            flags.Add("-pathmap:\"" + source + "=/game\"");
            try
            {
                PlayerSettings.SetAdditionalCompilerArguments(target,flags.ToArray());
                return BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                PlayerSettings.SetAdditionalCompilerArguments(target,original);
                AssetDatabase.SaveAssets();
            }
        }

        static void Build(bool lab,bool timings=false)
        {
            Configure();
            if (!File.Exists("Assets/Plugins/x86_64/meme_duel_core.dll"))
                throw new FileNotFoundException("Build the Rust core with scripts/arena/build.ps1 first.");
            var args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, "-duelPackage");
            string name = lab ? "RoomLab" : timings ? "Timings" : "Windows";
            if (index >= 0)
            {
                string id = index+1 < args.Length ? args[index+1] : "";
                if (lab || timings || !System.Text.RegularExpressions.Regex.IsMatch(id, @"\ARelease-[a-f0-9]{32}\z"))
                    throw new System.ArgumentException("Invalid release directory");
                name = Path.Combine("Releases", id, "Windows");
            }
            var folder = Path.GetFullPath("../../arena/out/" + name);
            if (index >= 0 && Directory.Exists(folder))
                throw new IOException("Release builds require a fresh directory.");
            Directory.CreateDirectory(folder);
            var options = new BuildPlayerOptions {
                scenes = new [] { Startup },
                locationPathName = Path.Combine(folder, "MemeDuel.exe"),
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = lab ? new [] { "DUEL_ROOM_LAB" } : System.Array.Empty<string>(),
                options = BuildOptions.None
            };
            using var familiars = BakeFamiliars.ForBuild();
            var result = (index >= 0 ? BuildPackage(options) : BuildPipeline.BuildPlayer(options)).summary;
            if (result.result != BuildResult.Succeeded)
                throw new System.Exception("Build failed with " + result.totalErrors + " error(s)");
            Debug.Log("Meme Duel • Windows • " + result.totalSize + " bytes • " + result.totalWarnings + " warnings");
        }
    }
}

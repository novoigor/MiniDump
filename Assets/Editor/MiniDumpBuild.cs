using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace MiniDump
{
    internal static class MiniDumpBuild
    {
        const string scene = "Assets/Scenes/MiniDump.unity";

        [MenuItem("Mini-svalka/Open playable scene")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(scene);
        }

        [MenuItem("Mini-svalka/Build Windows x64")]
        public static void Windows()
        {
            Build(BuildTarget.StandaloneWindows64,"Builds/Windows/MiniDump.exe");
        }

        [MenuItem("Mini-svalka/Build Linux x64")]
        public static void Linux()
        {
            Build(BuildTarget.StandaloneLinux64,"Builds/Linux/MiniDump.x86_64");
        }

        static void Build(BuildTarget target,string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
                throw new InvalidOperationException("Install the build module for " + target + " in Unity Hub.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var settings = new BuildPlayerOptions {
                scenes = new[] { scene }, locationPathName = path,
                target = target, options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(settings);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Build failed: " + report.summary.result);
            UnityEngine.Debug.Log("MINI_DUMP_BUILD_PASS " + report.summary.outputPath);
        }
    }
}

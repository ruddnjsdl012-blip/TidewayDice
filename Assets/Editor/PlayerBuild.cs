using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tideway.Editor
{
    public static class PlayerBuild
    {
        [MenuItem("Tideway/Bind Table Scene")]
        public static void Bind()
        {
            ProjectSetup.Prepare();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ProjectSetup.ScenePath)
                scene = EditorSceneManager.OpenScene(ProjectSetup.ScenePath, OpenSceneMode.Single);
            if (!UnityEngine.Object.FindFirstObjectByType<GameApp>())
            {
                new GameObject("Tideway Dice", typeof(GameApp));
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Table 씬 저장 실패");
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Brand/CompassDie.png");
            if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            Debug.Log("TIDEWAY_SCENE_BOUND");
        }

        [MenuItem("Tideway/Build Windows")]
        public static void Windows()
        {
            Bind();
            const string dest = "Builds/Windows";
            Directory.CreateDirectory(dest);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = dest + "/TidewayDice.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("빌드 실패 " + report.summary.totalErrors);
            Directory.CreateDirectory(dest + "/Licenses");
            foreach (var file in Directory.GetFiles("ThirdParty", "*.txt"))
                File.Copy(file, dest + "/Licenses/" + Path.GetFileName(file), true);
            if (File.Exists("Docs/PLAY.txt"))
                File.Copy("Docs/PLAY.txt", dest + "/PLAY.txt", true);
            Debug.Log($"TIDEWAY_BUILD_OK bytes={report.summary.totalSize} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings}");
        }
    }
}

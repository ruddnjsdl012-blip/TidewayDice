using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tideway.Editor
{
    public static class BrowserBuild
    {
        [MenuItem("Tideway/Build Web")]
        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new InvalidOperationException("Web 플랫폼으로 전환한 뒤 다시 실행하세요.");
            const string dest = "Builds/WebPlayer";
            Directory.CreateDirectory(dest);
            string template = PlayerSettings.WebGL.template;
            var format = PlayerSettings.WebGL.compressionFormat;
            bool fallback = PlayerSettings.WebGL.decompressionFallback;
            bool caching = PlayerSettings.WebGL.dataCaching;
            bool splash = PlayerSettings.SplashScreen.show;
            try
            {
                PlayerSettings.WebGL.template = "APPLICATION:Minimal";
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.dataCaching = false;
                PlayerSettings.SplashScreen.show = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = dest,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("웹 빌드 실패 " + report.summary.totalErrors);
                Debug.Log($"TIDEWAY_WEB_OK bytes={report.summary.totalSize} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings}");
            }
            finally
            {
                PlayerSettings.WebGL.template = template;
                PlayerSettings.WebGL.compressionFormat = format;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                PlayerSettings.WebGL.dataCaching = caching;
                PlayerSettings.SplashScreen.show = splash;
            }
        }
    }
}

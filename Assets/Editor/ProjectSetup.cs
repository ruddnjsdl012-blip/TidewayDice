using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tideway.Editor
{
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Table.unity";

        [MenuItem("Tideway/Prepare Project")]
        public static void Prepare()
        {
            PlayerSettings.companyName = "Tideway";
            PlayerSettings.productName = "Tideway Dice";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.tideway.dice");
            PlayerSettings.defaultScreenWidth = 1440;
            PlayerSettings.defaultScreenHeight = 810;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camera.tag = "MainCamera";
                var lens = camera.GetComponent<Camera>();
                lens.clearFlags = CameraClearFlags.SolidColor;
                lens.backgroundColor = new Color32(5, 24, 31, 255);
                lens.orthographic = true;
                camera.transform.position = new Vector3(0, 0, -10);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("Cannot save table scene.");
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("TIDEWAY_SETUP_OK");
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CoinKnight.EditorTools
{
    /// <summary>
    /// Tự tạo scene Assets/Scenes/Main.unity (chỉ có Camera) và thêm vào Build Settings ngay lần đầu mở project.
    /// Toàn bộ game tự dựng khi bấm Play nên scene rất đơn giản.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static ProjectSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        static void Setup()
        {
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (PlayerSettings.productName != "Coin Knight") PlayerSettings.productName = "Coin Knight";
                if (PlayerSettings.companyName == "DefaultCompany") PlayerSettings.companyName = "CoinKnightStudio";
                if (!File.Exists(ScenePath)) CreateScene();
                EnsureInBuild();
                if (string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) && File.Exists(ScenePath)
                    && !EditorSceneManager.GetActiveScene().isDirty)
                    EditorSceneManager.OpenScene(ScenePath);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Coin Knight setup: " + e.Message);
            }
        }

        [MenuItem("Coin Knight/Tạo lại scene Main")]
        static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            Camera c = cam.AddComponent<Camera>();
            c.orthographic = true; c.orthographicSize = 7f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EnsureInBuild();
        }

        static void EnsureInBuild()
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list) if (s.path == ScenePath) return;
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        [MenuItem("Coin Knight/Build Windows (.exe)")]
        static void BuildWindows()
        {
            string dir = EditorUtility.SaveFolderPanel("Chọn thư mục xuất game", "", "");
            if (string.IsNullOrEmpty(dir)) return;
            EnsureInBuild();
            BuildPipeline.BuildPlayer(new[] { ScenePath }, Path.Combine(dir, "CoinKnight.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        }
    }
}

using System.IO;
using AnimalScanner.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AnimalScanner.EditorTools
{
    /// <summary>
    /// 第一次開專案時自動套用手機直式設定，也可以從選單「Animal Scanner」手動執行。
    /// 用程式設定 PlayerSettings，就不必把整個 ProjectSettings.asset 放進版控。
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string MainScenePath = "Assets/Scenes/Main.unity";
        const string SecretsDir = "Assets/Resources/Secrets";
        const string GalleryDefine = "ANIMALSCANNER_NATIVEGALLERY";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (PlayerSettings.productName != "Animal Scanner")
                {
                    ApplyMobileSettings();
                    Debug.Log("[Animal Scanner] 已自動套用手機直式專案設定。");
                }
                if (File.Exists(MainScenePath) && EditorSceneManager.GetActiveScene().path != MainScenePath
                    && string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    EditorSceneManager.OpenScene(MainScenePath);
                }
            };
        }

        [MenuItem("Animal Scanner/Apply Mobile Portrait Settings", priority = 0)]
        public static void ApplyMobileSettings()
        {
            PlayerSettings.companyName = "G15";
            PlayerSettings.productName = "Animal Scanner";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.g15.animalscanner");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.g15.animalscanner");
            PlayerSettings.bundleVersion = "0.1.0";

            // 直式
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Android
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;

            // iOS
            PlayerSettings.iOS.cameraUsageDescription = "需要使用相機拍攝動物照片進行辨識";

            // Game view 預設解析度建議：1080x1920 (請在 Game 視窗手動選擇)
            AddMainSceneToBuild();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Animal Scanner/Rebuild Main Scene", priority = 1)]
        public static void RebuildMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.957f, 0.945f, 0.918f);
            cam.orthographic = true;
            camGo.transform.position = new Vector3(0, 0, -10);

            new GameObject("App").AddComponent<App>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AddMainSceneToBuild();
            Debug.Log("[Animal Scanner] 已重建 " + MainScenePath);
        }

        static void AddMainSceneToBuild()
        {
            if (!File.Exists(MainScenePath)) return;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
        }

        [MenuItem("Animal Scanner/Create gemini_config.json", priority = 20)]
        public static void CreateSecretsConfig()
        {
            var target = Path.Combine(SecretsDir, "gemini_config.json");
            var example = Path.Combine(SecretsDir, "gemini_config.example.json");
            if (File.Exists(target))
            {
                EditorUtility.DisplayDialog("Animal Scanner", "gemini_config.json 已經存在，請直接編輯。", "OK");
            }
            else
            {
                Directory.CreateDirectory(SecretsDir);
                File.Copy(example, target);
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Animal Scanner",
                    "已建立 " + target + "\n請填入你的 Gemini API key(此檔案不會進版控)。", "OK");
            }
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(target);
            if (asset != null) { Selection.activeObject = asset; EditorGUIUtility.PingObject(asset); }
        }

        [MenuItem("Animal Scanner/Enable NativeGallery Define", priority = 21)]
        public static void EnableGalleryDefine()
        {
            foreach (var t in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                var defines = PlayerSettings.GetScriptingDefineSymbols(t);
                if (!defines.Contains(GalleryDefine))
                    PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(defines) ? GalleryDefine : defines + ";" + GalleryDefine);
            }
            Debug.Log("[Animal Scanner] 已加入 " + GalleryDefine + "(請先安裝 NativeGallery，否則手機建置會編譯失敗)");
        }

        [MenuItem("Animal Scanner/Open Save Data Folder", priority = 40)]
        public static void OpenDataFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath + "/collection");

        [MenuItem("Animal Scanner/Clear Collection Data", priority = 41)]
        public static void ClearCollection()
        {
            var dir = Path.Combine(Application.persistentDataPath, "collection");
            if (!EditorUtility.DisplayDialog("Animal Scanner", "確定要清空本機圖鑑資料？\n" + dir, "清空", "取消")) return;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Debug.Log("[Animal Scanner] 已清空圖鑑資料");
        }
    }
}

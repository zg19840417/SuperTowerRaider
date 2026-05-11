#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SuperTower.Editor
{
    public static class ForceRefreshReloadTool
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string GameDataResourcesPath = "Assets/Resources/GameData/MVP";
        private static bool pendingRefresh;

        [MenuItem("SuperTower/Force Refresh Reload")]
        public static void ForceRefreshReload()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                pendingRefresh = true;
                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += RunPendingRefresh;
                Debug.Log("SuperTower: exiting Play Mode before force refresh.");
                return;
            }

            ForceRefreshReloadNow();
        }

        [MenuItem("SuperTower/Validate Resources Game Data")]
        public static void ValidateResourcesGameData()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            ValidateCoreGameDataResources();
        }

        private static void RunPendingRefresh()
        {
            EditorApplication.delayCall -= RunPendingRefresh;
            if (!pendingRefresh)
            {
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += RunPendingRefresh;
                return;
            }

            pendingRefresh = false;
            ForceRefreshReloadNow();
        }

        private static void ForceRefreshReloadNow()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                pendingRefresh = true;
                EditorApplication.delayCall += RunPendingRefresh;
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            ForceImportGameDataResources();
            ValidateCoreGameDataResources();
            ConfigurePlayModeStartScene();
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            EditorUtility.RequestScriptReload();
            Debug.Log("SuperTower: force refresh requested. Assets refreshed, Main scene opened, start scene configured, script reload queued.");
        }

        private static void ConfigurePlayModeStartScene()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
            if (scene != null)
            {
                EditorSceneManager.playModeStartScene = scene;
            }
        }

        private static void ForceImportGameDataResources()
        {
            var guids = AssetDatabase.FindAssets("", new[] { GameDataResourcesPath });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                }
            }
        }

        private static void ValidateCoreGameDataResources()
        {
            ValidateResource("language_text");
            ValidateResource("global_config");
            ValidateResource("character_model");
            ValidateResource("skill");
        }

        private static void ValidateResource(string fileName)
        {
            var assetPath = $"{GameDataResourcesPath}/{fileName}.json";
            var assetDatabaseAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
            var resourcesAsset = Resources.Load<TextAsset>($"GameData/MVP/{fileName}");
            Debug.Log(
                $"SuperTower: resource check {fileName}, "
                + $"AssetDatabase={(assetDatabaseAsset == null ? "missing" : assetDatabaseAsset.text.Length.ToString())}, "
                + $"Resources={(resourcesAsset == null ? "missing" : resourcesAsset.text.Length.ToString())}.");
        }
    }
}
#endif

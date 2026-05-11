#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SuperTower.Editor
{
    public static class ForceRefreshReloadTool
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";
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
            ConfigurePlayModeStartScene();
            EditorUtility.RequestScriptReload();
            Debug.Log("SuperTower: force refresh requested. Assets refreshed, start scene configured, script reload queued.");
        }

        private static void ConfigurePlayModeStartScene()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
            if (scene != null)
            {
                EditorSceneManager.playModeStartScene = scene;
            }
        }
    }
}
#endif

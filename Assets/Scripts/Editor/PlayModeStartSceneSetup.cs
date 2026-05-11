#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SuperTower.Editor
{
    [InitializeOnLoad]
    public static class PlayModeStartSceneSetup
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";

        static PlayModeStartSceneSetup()
        {
            EditorApplication.delayCall += ConfigureEditorScene;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                if (!OpenMainSceneForPlay())
                {
                    EditorApplication.isPlaying = false;
                    return;
                }

                ConfigurePlayModeStartScene();
            }
        }

        private static void ConfigurePlayModeStartScene()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
            if (scene != null)
            {
                EditorSceneManager.playModeStartScene = scene;
            }
        }

        private static void ConfigureEditorScene()
        {
            ConfigurePlayModeStartScene();

            var activeScene = EditorSceneManager.GetActiveScene();
            if (!EditorApplication.isPlayingOrWillChangePlaymode
                && string.IsNullOrEmpty(activeScene.path)
                && !activeScene.isDirty)
            {
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                Debug.Log("SuperTower: Main scene opened because the editor was on an empty backup scene.");
            }
        }

        private static bool OpenMainSceneForPlay()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            Debug.Log($"SuperTower: preparing Play Mode. Active scene: '{activeScene.path}'.");
            if (activeScene.path == MainScenePath)
            {
                Debug.Log("SuperTower: Main scene already active for Play Mode.");
                return true;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("SuperTower: Play Mode canceled because current scene changes were not saved.");
                return false;
            }

            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Debug.Log("SuperTower: Main scene opened for Play Mode.");
            return true;
        }
    }
}
#endif

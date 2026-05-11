#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SuperTower.Editor
{
    [InitializeOnLoad]
    public static class PlayModeStartSceneSetup
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";

        static PlayModeStartSceneSetup()
        {
            EditorApplication.delayCall += ConfigurePlayModeStartScene;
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

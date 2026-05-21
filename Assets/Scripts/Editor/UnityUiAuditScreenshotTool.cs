#if UNITY_EDITOR
using System.Collections;
using System.IO;
using SuperTower.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SuperTower.Editor
{
    [InitializeOnLoad]
    public static class UnityUiAuditScreenshotTool
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string RequestPath = "generated/audit/request_unity_ui_screenshots.flag";
        private const string DonePath = "generated/audit/unity_ui_screenshots_done.txt";
        private const string OutputDirectory = "generated/audit/unity-ui-screenshots";

        private static readonly UiAuditTarget[] Targets =
        {
            new UiAuditTarget("login", "01-login"),
            new UiAuditTarget("settings", "02-settings"),
            new UiAuditTarget("battle", "03-battle"),
            new UiAuditTarget("role", "04-role"),
            new UiAuditTarget("recruit", "05-recruit"),
            new UiAuditTarget("recruit_reveal", "06-recruit-reveal"),
            new UiAuditTarget("dungeon", "07-dungeon"),
            new UiAuditTarget("codex", "08-codex"),
        };

        private static bool running;

        static UnityUiAuditScreenshotTool()
        {
            EditorApplication.delayCall += TryStartFromRequest;
            EditorApplication.update += TryStartFromRequest;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("SuperTower/UI Audit/Capture Screenshots")]
        public static void CaptureScreenshotsFromMenu()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RequestPath));
            File.WriteAllText(RequestPath, "requested");
            TryStartFromRequest();
        }

        private static void TryStartFromRequest()
        {
            if (running)
            {
                return;
            }

            if (!File.Exists(RequestPath))
            {
                return;
            }

            Directory.CreateDirectory(OutputDirectory);
            foreach (var file in Directory.GetFiles(OutputDirectory, "*.png"))
            {
                File.Delete(file);
            }

            running = true;
            File.WriteAllText(DonePath, "starting");
            if (EditorApplication.isPlaying)
            {
                EditorCoroutineRunner.Start(CaptureRoutine());
                return;
            }

            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                EditorApplication.EnterPlaymode();
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!running || state != PlayModeStateChange.EnteredPlayMode)
            {
                return;
            }

            EditorCoroutineRunner.Start(CaptureRoutine());
        }

        private static IEnumerator CaptureRoutine()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            var root = Object.FindAnyObjectByType<GameUiRoot>();
            if (root == null)
            {
                Finish("failed: GameUiRoot not found");
                yield break;
            }

            foreach (var target in Targets)
            {
                root.EditorShowUiAuditScreen(target.ScreenId);
                yield return new WaitForSecondsRealtime(0.8f);
                Canvas.ForceUpdateCanvases();
                yield return new WaitForEndOfFrame();
                var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(OutputDirectory, target.FileName + ".png"), screenshot.EncodeToPNG());
                Object.Destroy(screenshot);
                yield return new WaitForSecondsRealtime(0.8f);
            }

            yield return new WaitForSecondsRealtime(1f);
            Finish("completed");
        }

        private static void Finish(string message)
        {
            File.WriteAllText(DonePath, message);
            if (File.Exists(RequestPath))
            {
                File.Delete(RequestPath);
            }

            running = false;
            EditorApplication.ExitPlaymode();
        }

        private readonly struct UiAuditTarget
        {
            public UiAuditTarget(string screenId, string fileName)
            {
                ScreenId = screenId;
                FileName = fileName;
            }

            public string ScreenId { get; }
            public string FileName { get; }
        }
    }

    public static class EditorCoroutineRunner
    {
        private sealed class CoroutineHost : MonoBehaviour
        {
        }

        private static CoroutineHost host;

        public static void Start(IEnumerator routine)
        {
            if (host == null)
            {
                var go = new GameObject("EditorCoroutineRunner");
                Object.DontDestroyOnLoad(go);
                host = go.AddComponent<CoroutineHost>();
            }

            host.StartCoroutine(routine);
        }
    }
}
#endif

using System;
using System.Collections.Generic;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.UI;
using UnityEngine;

namespace SuperTower.Runtime.App
{
    public sealed class GameAppRoot : MonoBehaviour
    {
        [SerializeField] private string resourcesRoot = "GameData/MVP";
        [SerializeField] private int seed = 0;
        [SerializeField] private bool loadSaveOnStart = true;

        private GameRuntimeFacade runtime;
        private GameUiRoot uiRoot;
        private string status = "准备启动";
        private readonly List<string> logs = new List<string>();

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            InitializeRuntime();
            InitializeUi();
        }

        private void InitializeRuntime()
        {
            try
            {
                var files = ResourcesGameDataLoader.Load(resourcesRoot);
                var store = GameDataStore.Load(files);
                runtime = new GameRuntimeFacade(store, seed);
                if (loadSaveOnStart && runtime.Save.HasSave())
                {
                    var load = runtime.LoadGame();
                    if (load.Success)
                    {
                        AddLog("读取存档成功");
                    }
                    else
                    {
                        runtime.StartNewGame();
                        SaveCurrentAccountSilently();
                        AddLog("读档失败，新游戏");
                    }
                }
                else
                {
                    runtime.StartNewGame();
                    SaveCurrentAccountSilently();
                    AddLog("新游戏已开始");
                }

                status = "运行中";
            }
            catch (Exception ex)
            {
                status = "启动失败：" + ex.Message;
                AddLog(status);
                Debug.LogError(status);
            }
        }

        private void InitializeUi()
        {
            uiRoot = gameObject.GetComponent<GameUiRoot>();
            if (uiRoot == null)
            {
                uiRoot = gameObject.AddComponent<GameUiRoot>();
            }

            if (runtime != null && runtime.State != null)
            {
                uiRoot.Initialize(runtime, status, logs);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveCurrentAccountSilently();
                return;
            }

            EnsureTowerAutomationRunning();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveCurrentAccountSilently();
            }
            else
            {
                EnsureTowerAutomationRunning();
            }
        }

        private void OnApplicationQuit()
        {
            SaveCurrentAccountSilently();
        }

        private void OnDisable()
        {
            SaveCurrentAccountSilently();
        }

        private void EnsureTowerAutomationRunning()
        {
            if (uiRoot != null)
            {
                uiRoot.EnsureTowerAutomationRunning();
            }
        }

        private void SaveCurrentAccountSilently()
        {
            if (runtime == null || runtime.State == null)
            {
                return;
            }

            var save = runtime.SaveGame();
            if (!save.Success)
            {
                Debug.LogWarning("自动保存失败：" + FormatSaveReason(save.Reason));
            }
        }

        private string FormatSaveReason(string reason)
        {
            if (runtime == null || runtime.Language == null || string.IsNullOrWhiteSpace(reason))
            {
                return reason;
            }

            return reason.StartsWith("TXT_SAVE_", StringComparison.Ordinal)
                ? runtime.Language.Get(reason)
                : reason;
        }

        private void AddLog(string text)
        {
            logs.Insert(0, text);
            while (logs.Count > 20)
            {
                logs.RemoveAt(logs.Count - 1);
            }
        }
    }
}

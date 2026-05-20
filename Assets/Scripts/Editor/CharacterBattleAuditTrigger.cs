using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SuperTower.Editor
{
    [InitializeOnLoad]
    public static class CharacterBattleAuditTrigger
    {
        private const string RequestFileName = "character_battle_audit_request.txt";
        private const string RunningFileName = "character_battle_audit_request.running";
        private const string DoneFileName = "character_battle_audit_request.done";
        private const string ErrorFileName = "character_battle_audit_request.error";
        private static double nextCheckTime;
        private static bool running;

        static CharacterBattleAuditTrigger()
        {
            Debug.Log("Character battle audit trigger loaded. Request path: " + GetPath(RequestFileName));
            EditorApplication.update += CheckRequest;
            EditorApplication.delayCall += CheckRequest;
        }

        private static void CheckRequest()
        {
            if (running || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (EditorApplication.timeSinceStartup < nextCheckTime)
            {
                return;
            }

            nextCheckTime = EditorApplication.timeSinceStartup + 1.0;
            var requestPath = GetPath(RequestFileName);
            if (!File.Exists(requestPath))
            {
                return;
            }

            Debug.Log("Character battle audit trigger found request: " + requestPath);
            running = true;
            EditorApplication.delayCall += () =>
            {
                try
                {
                    RunRequest(requestPath);
                }
                finally
                {
                    running = false;
                }
            };
        }

        private static void RunRequest(string requestPath)
        {
            var runningPath = GetPath(RunningFileName);
            var donePath = GetPath(DoneFileName);
            var errorPath = GetPath(ErrorFileName);
            File.Delete(donePath);
            File.Delete(errorPath);
            if (File.Exists(runningPath))
            {
                File.Delete(runningPath);
            }

            File.Move(requestPath, runningPath);
            try
            {
                var options = ParseOptions(File.ReadAllLines(runningPath));
                var output = CharacterBattleAuditTool.Run(options);
                File.WriteAllText(donePath, output, System.Text.Encoding.UTF8);
                File.Delete(runningPath);
                Debug.Log("Character battle audit trigger complete: " + output);
            }
            catch (Exception ex)
            {
                File.WriteAllText(errorPath, ex.ToString(), System.Text.Encoding.UTF8);
                Debug.LogError("Character battle audit trigger failed: " + ex);
            }
        }

        private static CharacterBattleAuditTool.AuditOptions ParseOptions(IEnumerable<string> lines)
        {
            var options = new CharacterBattleAuditTool.AuditOptions();
            foreach (var line in lines)
            {
                var separator = line.IndexOf('=');
                if (separator <= 0)
                {
                    continue;
                }

                var key = line.Substring(0, separator).Trim();
                var value = line.Substring(separator + 1).Trim();
                if (string.Equals(key, "mode", StringComparison.OrdinalIgnoreCase))
                {
                    options.Quick = string.Equals(value, "quick", StringComparison.OrdinalIgnoreCase);
                    options.LegacySuspectsOnly = string.Equals(value, "legacy", StringComparison.OrdinalIgnoreCase);
                }
                else if (string.Equals(key, "maxCharacters", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxCharacters))
                {
                    options.MaxCharacters = maxCharacters;
                }
                else if (string.Equals(key, "offset", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset))
                {
                    options.CharacterOffset = offset;
                }
                else if (string.Equals(key, "output", StringComparison.OrdinalIgnoreCase))
                {
                    options.OutputPath = value;
                }
                else if (string.Equals(key, "levels", StringComparison.OrdinalIgnoreCase))
                {
                    options.Levels = ParseIntList(value);
                }
                else if (string.Equals(key, "stages", StringComparison.OrdinalIgnoreCase))
                {
                    options.Stages = ParseIntList(value);
                }
                else if (string.Equals(key, "seeds", StringComparison.OrdinalIgnoreCase))
                {
                    options.Seeds = ParseIntList(value);
                }
            }

            return options;
        }

        private static int[] ParseIntList(string value)
        {
            var result = new List<int>();
            foreach (var part in value.Split(','))
            {
                if (int.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var item))
                {
                    result.Add(item);
                }
            }

            return result.ToArray();
        }

        private static string GetPath(string fileName)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", fileName));
        }
    }
}
